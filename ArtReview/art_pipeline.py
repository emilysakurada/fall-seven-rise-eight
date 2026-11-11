#!/usr/bin/env python3
"""
Fall Seven, Rise Eight — art pipeline for the Figma-generated environment art.

    python3 art_pipeline.py RAW_DIR REF_DIR OUT_DIR [--preview]

RAW_DIR  full-resolution PNG/JPG exports from the Figma file "Fall Seven Rise Eight – Environment Art"
         (any file names: each export is matched to its asset by comparing it with the reference previews)
REF_DIR  the 19 reference previews (ArtReview/refs/<key>.jpg)
OUT_DIR  final, Unity-ready PNGs (exact canvas sizes from docs/ENVIRONMENT_ART_SPEC.md) + review_sheet.png

What it does (numpy + Pillow only):
  objects  key the flat #00FF00 / #FF00FF background to real alpha (despill on soft edges), fit to the spec canvas on its ground line
  trees    one bare tree = the shared trunk; spring/summer/autumn canopies are composited over that SAME trunk;
           winter = the bare tree + soft snow along the upper edges of the limbs → identical trunks and canvases
  weather  each 2×2 generation is split into four cells (256×256 sheet, 128 px cells) for particle texture-sheet animation
  skies    opaque, resized to 1920×1080 (the existing backdrop's size, so the parallax and its mirrored extension still fit)
--preview  allow building from the 256 px previews when a full-resolution export is missing (blurry; for layout checks only)
"""
import os, sys, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont

# key: (kind, output name, background, settings)
ASSETS = {
    "shrine":         ("object", "Shrine_Main",    "green",   dict(canvas=(760, 640), ground=600, height=559)),   # front beam lands 255 px above ground (bell anchor)
    "torii":          ("object", "Torii_Gate",     "green",   dict(canvas=(600, 640), ground=600, max=(560, 556))),
    "bell":           ("object", "Shrine_Bell",    "green",   dict(canvas=(160, 240), top=8, height=222)),         # hang ring at the top, rope tassel ~0.35 u above ground
    "lantern_stone":  ("object", "Lantern_Stone",  "green",   dict(canvas=(200, 260), ground=220, max=(184, 196))),
    "lantern_paper":  ("object", "Lantern_Paper",  "green",   dict(canvas=(160, 280), ground=240, max=(144, 220))),
    "tree_bare":      ("tree",   None,             "green",   {}),
    "canopy_spring":  ("canopy", "spring",         "green",   {}),
    "canopy_summer":  ("canopy", "summer",         "magenta", {}),
    "canopy_autumn":  ("canopy", "autumn",         "green",   {}),
    "weather_petals": ("sheet",  "Weather_Petals", "green",   {}),
    "weather_leaves": ("sheet",  "Weather_Leaves", "green",   {}),
    "weather_snow":   ("sheet",  "Weather_Snow",   "magenta", {}),
    "weather_rain":   ("sheet",  "Weather_Rain",   "magenta", {}),
    "weather_golden": ("sheet",  "Weather_Golden", "magenta", {}),
    "sky_spring":     ("sky",    "BG_Sky_Spring",  None, {}),
    "sky_rain":       ("sky",    "BG_Sky_Rain",    None, {}),
    "sky_autumn":     ("sky",    "BG_Sky_Autumn",  None, {}),
    "sky_winter":     ("sky",    "BG_Sky_Winter",  None, {}),
    "sky_golden":     ("sky",    "BG_Sky_Golden",  None, {}),
}
TREE_CANVAS, TREE_GROUND = (900, 1000), 960
CHOKE = 1                                                # matte choke in px (raised to 6 for 256 px previews)

# ------------------------------------------------------------------ keying
def key(img, bg, lo=24, hi=120, full_despill=False, choke=None):
    a = np.asarray(img.convert("RGB")).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    score = g - np.maximum(r, b) if bg == "green" else np.minimum(r, b) - g
    alpha = 1 - np.clip((score - lo) / (hi - lo), 0, 1)
    # un-mix soft edge pixels: observed = alpha·colour + (1 − alpha)·key colour  →  recover the colour itself
    keycol = np.array([0, 255, 0] if bg == "green" else [255, 0, 255], np.float32)
    edge = (alpha > 0.04) & (alpha < 0.98)
    for i, ch in enumerate((r, g, b)):
        un = (ch - (1 - alpha) * keycol[i]) / np.maximum(alpha, 0.04)
        ch[...] = np.where(edge, np.clip(un, 0, 255), ch)
    soft = np.ones_like(alpha, bool) if full_despill else alpha < 0.98   # despill the soft edge (or everything, for art with no real green/magenta)
    if bg == "green":
        g = np.where(soft & (score > 0), np.maximum(r, b), g)
    else:
        s = np.clip(np.minimum(r, b) - g, 0, None)
        r = np.where(soft, r - s, r); b = np.where(soft, b - s, b)
    for _ in range(CHOKE if choke is None else choke):  # shrink the matte to drop the compression fringe
        p_ = np.pad(alpha, 1, mode="edge")
        alpha = np.minimum.reduce([p_[1:-1, 1:-1], p_[:-2, 1:-1], p_[2:, 1:-1], p_[1:-1, :-2], p_[1:-1, 2:]])
    return Image.fromarray(np.dstack([r, g, b, alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")

def bbox(im, thr=10):
    a = np.asarray(im)[..., 3]
    ys, xs = np.where(a > thr)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1

def crop(im): return im.crop(bbox(im))

def place(c, W, H, x=None, ground=None, top=None):
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = (W - c.width) // 2 if x is None else x
    py = ground - c.height if ground is not None else top if top is not None else (H - c.height) // 2
    canvas.alpha_composite(c, (int(px), int(py)))
    return canvas

def scaled(c, s): return c.resize((max(1, round(c.width * s)), max(1, round(c.height * s))), Image.LANCZOS)

def make_object(im, bg, cfg):
    c = crop(key(im, bg)); W, H = cfg["canvas"]
    if "height" in cfg: s = cfg["height"] / c.height
    else: s = min(cfg["max"][0] / c.width, cfg["max"][1] / c.height)
    s = min(s, (W - 16) / c.width)                         # always keep the side padding
    c = scaled(c, s)
    return place(c, W, H, ground=cfg.get("ground"), top=cfg.get("top"))

# ------------------------------------------------------------------ trees
def blur(a, n=2):
    for _ in range(n):
        p = np.pad(a, 1, mode="edge")
        a = (p[:-2, :-2] + p[:-2, 1:-1] + p[:-2, 2:] + p[1:-1, :-2] + p[1:-1, 1:-1] + p[1:-1, 2:] + p[2:, :-2] + p[2:, 1:-1] + p[2:, 2:]) / 9
    return a

def shift(m, dy):  # dy < 0 moves content up
    out = np.zeros_like(m)
    if dy < 0: out[:dy] = m[-dy:]
    else: out[dy:] = m[:m.shape[0] - dy]
    return out

def make_trees(bare_img, canopies):
    W, H = TREE_CANVAS
    bare = crop(key(bare_img, "green", full_despill=True, choke=1))        # bark is never green; keep the fine twigs
    s = min((W - 40) / bare.width, (TREE_GROUND - 40) / bare.height)
    bare = place(scaled(bare, s), W, H, ground=TREE_GROUND + 6)          # roots may sit a few px below the ground line
    x0, y0, x1, y1 = bbox(bare); tw, th = x1 - x0, y1 - y0
    out = {"Tree_Trunk": bare}
    for season, (img, bg) in canopies.items():
        c = crop(key(img, bg, full_despill=(season != "summer"))); c = scaled(c, tw * 1.04 / c.width)
        tree = bare.copy()
        tree.alpha_composite(c, (int((x0 + x1) / 2 - c.width / 2), int(y0 - 0.05 * th)))
        out["Tree_" + season.capitalize()] = tree
    # winter: the same bare tree with soft snow along the upper edges of its limbs
    a = np.asarray(bare).astype(np.float32); solid = a[..., 3] > 128
    top_edge = solid & ~shift(solid, 1)                                     # solid pixel with empty space above
    rng = np.random.default_rng(8)
    lump = blur(rng.random((H, W)).astype(np.float32), 6)                   # uneven, lumpy snow
    depth = (3 + 6 * (lump - lump.min()) / (np.ptp(lump) + 1e-6)).astype(int)
    cap = np.zeros_like(solid)
    for k in range(0, 10): cap |= shift(top_edge, -k) & (depth >= k)        # 3–9 px of snow resting on each limb
    cap |= shift(top_edge, 1) & solid                                        # frost the very top of the bark
    cap &= np.arange(H)[:, None] < y0 + 0.62 * th                           # snow on the limbs, not down the trunk
    snow = np.clip(blur(cap.astype(np.float32), 2) * 1.15, 0, 1)
    snow_rgb = np.array([247, 249, 255], np.float32)
    rgb = a[..., :3] * (1 - snow[..., None]) + snow_rgb * snow[..., None]
    alpha = np.maximum(a[..., 3], snow * 255)
    out["Tree_Winter"] = Image.fromarray(np.dstack([rgb, alpha]).clip(0, 255).astype(np.uint8), "RGBA")
    return out

# ------------------------------------------------------------------ weather sheets
def make_sheet(im, bg, cell=128, inner=112):
    k = key(im, bg); w, h = k.size
    sheet = Image.new("RGBA", (cell * 2, cell * 2), (0, 0, 0, 0))
    for j in range(2):
        for i in range(2):
            q = k.crop((i * w // 2, j * h // 2, (i + 1) * w // 2, (j + 1) * h // 2))
            try: q = crop(q)
            except ValueError: continue
            q = scaled(q, min(inner / q.width, inner / q.height))
            sheet.alpha_composite(q, (i * cell + (cell - q.width) // 2, j * cell + (cell - q.height) // 2))
    return sheet

def make_sky(im): return im.convert("RGB").resize((1920, 1080), Image.LANCZOS).convert("RGBA")

# ------------------------------------------------------------------ matching exports to assets
def signature(im):
    return np.asarray(im.convert("RGB").resize((48, 48), Image.BILINEAR)).astype(np.float32).ravel()

def match(raw_paths, refs):
    sig_ref = {k: (signature(im), im.width / im.height) for k, im in refs.items()}
    pairs = []
    for p in raw_paths:
        im = Image.open(p); s = signature(im); ar = im.width / im.height
        for k, (sr, rar) in sig_ref.items():
            d = np.mean((s - sr) ** 2) * (1 + 4 * abs(np.log(ar / rar)))
            pairs.append((d, p, k))
    taken_p, taken_k, result = set(), set(), {}
    for d, p, k in sorted(pairs):
        if p in taken_p or k in taken_k or d > 2500: continue
        taken_p.add(p); taken_k.add(k); result[k] = p
    return result

# ------------------------------------------------------------------ review sheet
def review_sheet(out, path):
    names = list(out.keys()); cols = 6; cw, ch = 300, 330
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cw, rows * ch), (238, 230, 214, 255))
    d = ImageDraw.Draw(sheet)
    try: font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 14)
    except OSError: font = ImageFont.load_default()
    for i, n in enumerate(names):
        im = out[n]; x, y = (i % cols) * cw, (i // cols) * ch
        bgc = (58, 50, 68, 255) if n.startswith("Weather") else (169, 212, 228, 255)
        tile = Image.new("RGBA", (cw - 20, ch - 50), bgc)
        t = im.copy(); t.thumbnail((cw - 30, ch - 60)); tile.alpha_composite(t, ((tile.width - t.width) // 2, (tile.height - t.height) // 2))
        sheet.alpha_composite(tile, (x + 10, y + 10))
        d.text((x + 12, y + ch - 36), f"{n}.png  {im.width}×{im.height}", fill=(40, 30, 40, 255), font=font)
    sheet.convert("RGB").save(path)

# ------------------------------------------------------------------ main
def main():
    global CHOKE
    raw_dir, ref_dir, out_dir = sys.argv[1:4]; preview = "--preview" in sys.argv
    os.makedirs(out_dir, exist_ok=True)
    refs = {os.path.splitext(os.path.basename(p))[0]: Image.open(p) for p in glob.glob(os.path.join(ref_dir, "*.jpg"))}
    raws = [p for p in glob.glob(os.path.join(raw_dir, "*")) if p.lower().endswith((".png", ".jpg", ".jpeg"))]
    found = match(raws, refs)
    src, notes = {}, []
    for k in ASSETS:
        if k in found: src[k] = Image.open(found[k]); notes.append(f"  {k:15s} ← {os.path.basename(found[k])}")
        elif preview and k in refs:
            r = refs[k]; src[k] = r.resize((r.width * 4, r.height * 4), Image.LANCZOS); notes.append(f"  {k:15s} ← PREVIEW ONLY (256 px)")
            src[k].info["preview"] = True
        else: notes.append(f"  {k:15s} ← missing")
    out = {}
    for k, (kind, name, bg, cfg) in ASSETS.items():
        if k not in src: continue
        CHOKE = 6 if src[k].info.get("preview") else 1
        if kind == "object": out[name] = make_object(src[k], bg, cfg)
        elif kind == "sheet": out[name] = make_sheet(src[k], bg)
        elif kind == "sky": out[name] = make_sky(src[k])
    if "tree_bare" in src:
        CHOKE = 6 if src["tree_bare"].info.get("preview") else 1
        canopies = {ASSETS[k][1]: (src[k], ASSETS[k][2]) for k in ("canopy_spring", "canopy_summer", "canopy_autumn") if k in src}
        out.update(make_trees(src["tree_bare"], canopies))
    for n, im in out.items(): im.save(os.path.join(out_dir, n + ".png"))
    review_sheet(out, os.path.join(out_dir, "review_sheet.jpg"))
    print("\n".join(notes)); print(f"wrote {len(out)} sprites to {out_dir}")

if __name__ == "__main__":
    main()
