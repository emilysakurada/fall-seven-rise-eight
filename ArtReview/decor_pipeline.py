#!/usr/bin/env python3
"""
Fall Seven, Rise Eight — path decor: 3 flower clumps, 3 moss patches, 3 stones.

    python3 decor_pipeline.py RAW_DIR REF_DIR OUT_DIR [--preview]

RAW_DIR  full-resolution PNG exports of the three Figma images (file "Fall Seven Rise Eight – Fallen Log",
         frames: flowers, moss, stones). Any file names: each export is matched to its set by comparing it
         with the small reference previews in REF_DIR (flowers.jpg, moss.jpg, stones.jpg).
OUT_DIR  Unity-ready PNGs (transparent, 100 px = 1 unit, ground line DECOR_GROUND px above the bottom) + review sheet.
--preview  build from the 256 px previews when no export is found (soft; for approving the look only).

Needs numpy + Pillow. Uses the keying from art_pipeline.py (edge un-mixing, despill, matte choke).
"""
import os, sys, glob
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import art_pipeline as ap

# set: (background, [(output name, canvas W, canvas H, art height px, ground line px above the canvas bottom)] left → right)
# 100 px = 1 unit. Fixed canvases so the pivots in EnvironmentArtInstaller.cs never change: pivot = (0.5, ground / H).
# The art's base sits a few px below the ground line so it looks set into the path, not pasted on top.
SETS = {
    "flowers": ("magenta", [("Decor_Flowers_White", 140, 80, 56, 8), ("Decor_Flowers_Yellow", 140, 80, 62, 8), ("Decor_Flowers_Blue", 140, 80, 54, 8)]),
    "moss":    ("magenta", [("Decor_Moss_Small", 48, 28, 18, 6), ("Decor_Moss_Medium", 96, 40, 28, 8), ("Decor_Moss_Large", 200, 44, 32, 8)]),
    "stones":  ("green",   [("Decor_Stone_Small", 48, 32, 20, 6), ("Decor_Stone_Medium", 88, 52, 38, 8), ("Decor_Stone_Large", 160, 84, 66, 12)]),
}
SINK = {"flowers": 4, "moss": 4, "stones": 5}   # px of the art below the ground line

def match(raw_paths, ref_dir):
    refs = {k: np.asarray(Image.open(os.path.join(ref_dir, k + ".jpg")).convert("RGB").resize((128, 55)), np.float32) for k in SETS}
    found = {}
    for p in raw_paths:
        a = np.asarray(Image.open(p).convert("RGB").resize((128, 55)), np.float32)
        k = min(refs, key=lambda k: ((refs[k] - a) ** 2).mean())
        found.setdefault(k, p)
    return found

def split(alpha, n):
    """Left-to-right items: columns with any opaque pixel, merged across small gaps, the n widest runs."""
    cols = (alpha > 0.25).any(axis=0)
    runs, x = [], 0
    W = len(cols)
    while x < W:
        if cols[x]:
            s = x
            while x < W and cols[x]: x += 1
            runs.append([s, x])
        x += 1
    merged = []
    gap = max(3, W // 80)
    for r in runs:
        if merged and r[0] - merged[-1][1] <= gap: merged[-1][1] = r[1]
        else: merged.append(r)
    merged = sorted(sorted(merged, key=lambda r: r[1] - r[0], reverse=True)[:n])
    if len(merged) != n: raise SystemExit("expected %d items, found %d" % (n, len(merged)))
    return merged

def build(path, setname, out_dir, preview):
    bg, items = SETS[setname]
    im = Image.open(path).convert("RGB")
    if preview: im = im.resize((im.width * 4, im.height * 4), Image.LANCZOS)
    keyed = ap.key(im, bg, choke=3 if preview else 1, full_despill=(setname == "stones"))
    alpha = np.asarray(keyed)[..., 3] / 255.0
    made = []
    for (name, W, H, h, ground), (x0, x1) in zip(items, split(alpha, len(items))):
        part = keyed.crop((x0, 0, x1, keyed.height))
        part = part.crop(ap.bbox(part, thr=24))
        s = min(h / part.height, (W - 8) / part.width)
        part = ap.scaled(part, s)
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        bottom = H - ground + SINK[setname]                         # art bottom, from the top of the canvas
        canvas.alpha_composite(part, ((W - part.width) // 2, bottom - part.height))
        canvas.save(os.path.join(out_dir, name + ".png"))
        made.append((name, W, H, 0.5, round(ground / H, 4)))
    return made

def sheet(out_dir, rows):
    scale, gap = 3, 30
    names = [r for row in rows for r in row]
    width = max(sum(Image.open(os.path.join(out_dir, r[0] + ".png")).width * scale + gap for r in row) for row in rows) + gap
    heights = [max(Image.open(os.path.join(out_dir, r[0] + ".png")).height for r in row) * scale + 70 for row in rows]
    img = Image.new("RGBA", (width, sum(heights) + gap), (238, 230, 214, 255))
    d = ImageDraw.Draw(img)
    y = gap
    for row, rh in zip(rows, heights):
        x = gap
        for name, W, H, px, py in row:
            sp = Image.open(os.path.join(out_dir, name + ".png"))
            sp = sp.resize((sp.width * scale, sp.height * scale), Image.LANCZOS)
            base = y + rh - 50
            d.line([(x - 10, base), (x + sp.width + 10, base)], fill=(120, 110, 95, 255), width=2)   # ground line
            img.alpha_composite(sp, (x, int(base - sp.height + py * H * scale)))
            d.text((x, base + 8), "%s  %dx%d" % (name.replace("Decor_", ""), W, H), fill=(70, 60, 50, 255))
            x += sp.width + gap
        y += rh
    img.convert("RGB").save(os.path.join(out_dir, "decor_review_sheet.png"))

def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    preview = "--preview" in sys.argv
    raw_dir, ref_dir, out_dir = args
    os.makedirs(out_dir, exist_ok=True)
    raws = sorted(glob.glob(os.path.join(raw_dir, "*.png")) + glob.glob(os.path.join(raw_dir, "*.jpg")))
    found = match(raws, ref_dir) if raws else {}
    rows = []
    for k in SETS:
        p = found.get(k)
        use_preview = False
        if p is None:
            if not preview: raise SystemExit("no export found for '%s' in %s (add --preview to use the small previews)" % (k, raw_dir))
            p, use_preview = os.path.join(ref_dir, k + ".jpg"), True
        rows.append(build(p, k, out_dir, use_preview))
        print(k, "<-", os.path.basename(p), "(preview)" if use_preview else "")
    for row in rows:
        for name, W, H, px, py in row: print("  %-22s %4dx%-4d pivot (%.4f, %.4f)" % (name, W, H, px, py))
    sheet(out_dir, rows)

if __name__ == "__main__":
    main()
