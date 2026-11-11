# 七転び八起き — Environment Art Spec (Shrine, Torii, Seasonal Trees, Props)

**Status:** specification, layout templates and Unity installer are done. **None of the 30 art PNGs exist yet.**
They must be painted by hand or made with an image generator, then dropped into the folders below. Until then,
the game keeps its current placeholders and nothing changes in play.

- Visual reference: the concept board (`ChatGPT Image Nov 7 2026 09_40_21 AM.png`): the torii, lanterns and stone stairs in the hero panel, and the seasonal cherry tree in the "World shifts with each attempt" strip.
- Templates: `docs/art-templates/<Name>_TEMPLATE.png`. Each is a transparent PNG at the exact canvas size, showing the pivot, ground line, padding, key anchors, keep-clear zones and a true-scale daruma silhouette. Paint on a layer above the template, then hide the template before export.

---

## 1. Shared style (use in every prompt)

> Hand-painted watercolor and gouache illustration for a Japanese storybook side-scrolling game. Soft, visible brush texture and paper grain,
> gentle pigment pooling at edges, warm afternoon light from the upper left, slightly stylized cute proportions. Pure side view
> (orthographic, no perspective, no isometric angle). Single isolated object, centered, on a fully transparent background.
> No scenery, no ground plane, no cast shadow beyond the object's own base, no text, no border, no frame.
> Soft dark plum edges (#3E3040) where needed; never hard black outlines. Not vector, not pixel art, not photorealistic.

**Palette** (sampled from the concept board and the existing terrain):

| Use | Colour |
|---|---|
| Torii / shrine vermilion | lit #EF6156 · mid #C44C47 · shade #A54341 |
| Roof red-brown | #9E332E · shade #882824 |
| Black lacquer (kasagi, caps) | #54454B (warm, never pure black) |
| Cherry blossom | light #F9D6D4 · mid #E097B7 · deep #C77CA0 |
| Stone (matches the game's platforms) | #7D6881 · #6D5E73 · #625667 |
| Moss / grass | #9DBA6A · #7A9E52 · #5F7F45 |
| Lantern light | #FEFAED · #FDECB4 · #FBD18A |
| Wood | #8A5A3C · #6E4630 |
| Distant atmosphere | lilac #8F86C2 · paper cream #FCEDDB |

## 2. Technical rules (every file)

- PNG, RGBA with **real alpha** (no white, black, checkerboard or chroma backgrounds left in the file).
- Exact canvas size from the table below. **100 pixels per unit**, the same as all game art (1 unit = 100 px; the daruma is about 120 px tall).
- Keep the art inside the padding box on the template (8 px, or 4 px on tiny sprites). Soft edges must fade to 0 alpha before the canvas edge.
- Ground-standing objects: their base touches the template's **ground line** (40 px above the canvas bottom for buildings, trees and lanterns). Roots and foundations may go up to 20 px below it.
- File names exactly as listed (case-sensitive). Don't add suffixes.
- If the generator can't output transparency, generate on flat #00FF00, cut it out with a soft matte, and check that no green fringe remains.

**Consistency for the trees:** paint `Tree_Trunk` + `Tree_Branches` first. Make each season by adding foliage, blossom or snow
**on top of an unchanged copy** of trunk + branches on the same canvas. Don't redraw the trunk per season. With an image model,
use the trunk image as the init/reference image at low strength and inpaint only the canopy zone.

## 3. Asset manifest

Folder root: `Assets/FallSevenRiseEight/Art/Environment/`. Pivot = Unity normalized (x, y from bottom-left). Order = sorting order (one sorting layer; the player is 10, the terrain 0, the far backdrop −30).
**Req** = used by the installer; **opt** = optional layer.

### A. Shrine (`Shrine/`), priority 1

| File | Canvas | Pivot | Order | Req | Content |
|---|---|---|---|---|---|
| Shrine_Main | 760×640 | 0.5, 0.0625 | −3 | req | Small mountain shrine hall (haiden) seen straight from the front-side: raised wooden floor 0.8 u, vermilion posts, plaster walls, central doorway (template box), sweeping roof with upturned eaves and crossed chigi, about 6.4 u wide. **No steps** (separate). The front tie-beam underside must sit exactly on the bell anchor (2.55 u above ground, centred). |
| Shrine_Roof | 760×640 | same | 0 | opt | The roof alone, in exactly the same place as in Shrine_Main; drawn in front of the bell hanger. |
| Shrine_Entrance | 760×640 | same | −2 | opt | Doorway detail layer only: noren curtain, offering box (saisen-bako), lattice doors, same position. |
| Shrine_Steps | 760×640 | same | −1 | req | Three weathered stone steps from the ground line up to the hall floor, x 280–480, mossy edges. |
| Shrine_Glow | 760×640 | same | −2 | opt | Warm, soft light spilling from the doorway and under the eaves; transparent except the glow. |
| Shrine_Bell | 128×128 | 0.5, 0.9375 | −1 | req | Brass suzu bell with a slit and a small hanger loop. The hang point is 8 px below the top edge; the rope attaches 72 px below the hang point. |
| Shrine_BellRope | 64×160 | 0.5, 0.95 | −1 | req | Braided red/white/purple rope (suzu-no-o) with a tassel; hangs straight down from the attach point at the top. |

### B. Torii (`Torii/`), priority 1

| File | Canvas | Pivot | Order | Req | Content |
|---|---|---|---|---|---|
| Torii_Gate | 600×640 | 0.5, 0.0625 | −2 | req | Myōjin torii in vermilion: two slightly leaning pillars centred ±1.2 u, nuki tie-beam, gakuzuka strut with a plaque, shimaki, and a black upswept kasagi. Subtle weathering, chipped paint, hand-painted highlights on the lit side, dark kamebara bases. The beams must stay **above 3.4 u** (the red keep-clear zone) so the daruma reads clearly beneath. About 5.6 u tall. |
| Torii_Gate_Back | 600×640 | same | −4 | opt | Rear layer: far-side pillar edges and shadow only. |
| Torii_Gate_Details | 600×640 | same | −1 | opt | Accents only: plaque lettering, small shimenawa with shide on the nuki. |

### C. Seasonal trees (`Trees/`), priority 1

One tree design: a gnarled, storybook **yamazakura (mountain cherry)**. A leaning trunk splits into 3–4 sweeping limbs, giving a wide umbrella canopy like the concept's left-hand tree.

| File | Canvas | Pivot | Order | Req | Content |
|---|---|---|---|---|---|
| Tree_Spring | 900×1000 | 0.5, 0.04 | −10 | req | Full pink blossom, a few petals drifting near the canopy. |
| Tree_Summer | 900×1000 | same | −10 | req | Dense fresh-green leaves with light dappling. |
| Tree_Autumn | 900×1000 | same | −10 | req | Orange, red and golden leaves, a little sparse. |
| Tree_Winter | 900×1000 | same | −10 | req | Bare branches with soft snow on the upper sides of the limbs. |
| Tree_Trunk | 900×1000 | same | — | opt | The trunk only, identical to the four seasons (master layer). |
| Tree_Branches | 900×1000 | same | — | opt | The major branches only, identical to the four seasons (master layer). |
| Tree_Foreground_Spring/Summer/Autumn/Winter | 1400×560 | 0.5, 1 | 30 | req | A blossoming or leafy branch entering from the **top edge**, slightly out of focus with a softer wash. Foliage stays in the top 300 px; the red keep-clear zone stays empty. It hangs at the top of the screen in front of the player with gentle parallax. |

The trunk base centre is at (450, 960) px for every tree file. The canopy stays inside the template's canopy box.

### D. Props (`Props/`), priority 2

| File | Canvas | Pivot | Order | Content |
|---|---|---|---|---|
| Lantern_Stone | 200×260 | 0.5, 0.1538 | −1 | Granite tōrō (~1.9 u): base, post, fire box with paper windows (light centre at the template mark), umbrella cap, moss. |
| Lantern_Wooden | 160×280 | 0.5, 0.1429 | −1 | Wooden post lantern with a small hip roof and a paper box (~2.2 u), as on the concept's left. |
| Lantern_Glow | 256×256 | 0.5, 0.5 | 3 | Soft radial warm glow (#FDECB4 → transparent), no hard edge. Placed on each lantern's light. |
| Shrine_Rope | 600×200 | 0.5, 0.9 | −2 | Thick shimenawa twisted straw rope sagging gently, with 4–5 zig-zag white shide papers; hangs along the hall's front beam. |
| Stone_Mossy | 220×140 | 0.5, 0.2857 | 2 | A rounded boulder with a moss cap, sitting on the ground line. |
| Flower_Cluster | 200×110 | 0.5, 0.2727 | 2 | Small white and pink wildflowers with leaves, rooted at the ground line. |
| Grass_Cluster | 200×110 | 0.5, 0.2727 | 2 | A tuft of soft grass in the game's moss greens. |
| Fallen_Leaves | 300×90 | 0.5, 0.3333 | 2 | A low drift of red, orange and gold leaves on the ground line (autumn only). |
| Snow_Cluster | 300×100 | 0.5, 0.3 | 2 | A soft snow mound with a blue-lilac shadow (winter only). |
| Sakura_Petals | 512×256 | 0.5, 0.5 | 3 | 20–30 loose petals, varied size and rotation, scattered (spring only; also usable as a particle texture). |

### Example full prompt (Torii_Gate)

> *[shared style]* A traditional Japanese myōjin torii gate in vermilion (#C44C47, lit #EF6156) with a black-lacquer upswept kasagi top beam
> (#54454B), shimaki and nuki crossbeams, a small dark plaque on the centre strut, slight weathering and chipped paint, warm highlights on the
> left side. Front view, 600×640 transparent canvas, base of the pillars on a line 40 px above the bottom edge, pillars centred 120 px either
> side of the middle, nothing below the top beams in the central 200 px opening.

Use the same pattern for every other file: the shared style, then the content cell from the table, then the canvas and anchor sentence from its template.

---

## 4. Unity import (automatic)

`SpriteImportRules` already applies the project standard to everything under `Art/`: Sprite (Single), 100 PPU, Full Rect mesh, bilinear,
no mipmaps, alpha is transparency. It now reads the **pivot for each file from the manifest** (`EnvironmentArtManifest` in
`EnvironmentArtInstaller.cs`). Nothing needs setting by hand. Max texture size is 2048, so every canvas here fits uncompressed in size.

## 5. Installing into the level

1. Drop the PNGs into `Art/Environment/Shrine | Torii | Trees | Props` and let Unity import them.
2. **Fall Seven ▸ Art ▸ Check Supplied Art.** This reports per file: found or missing, canvas size, real transparency, and padding.
3. **Fall Seven ▸ Art ▸ Install or Update Environment Art**, then Save.

It's safe to rerun, and you can rerun it whenever more files arrive. **Remove Environment Art** restores the placeholders.

What the installer does:

- Shrine and torii: places the new art at the current placeholder positions and hides (doesn't delete) `Torii (placeholder)` and `ShrineHall (placeholder)`.
- Bell: puts `EnvArt_Bell` and `EnvArt_BellRope` **under `Shrine_Ending/BellPivot`**, so the ending's eight-ring swing moves them, and hides `Bell (placeholder)`. The interaction zone isn't touched.
- Trees: places five midground seasonal trees (start, bridge landing, after the rising stone, the windy-passage landing, behind the shrine) at scale 0.75, order −10. Two foreground branches hang at the top of the frame, one near the start and one at the shrine, using the existing `ParallaxLayer` with factor 1.15 and locked to camera Y.
- Props: one stone lantern before the torii and two wooden lanterns flanking the hall entrance, each with a glow; a rope on the hall beam. Grass, flower and stone clusters every 4 units along each ground; seasonal leaves, snow and petals.
- **Nothing gameplay-related changes:** no colliders, triggers, checkpoints, obstacles, camera limits or ending logic.
- A level rebuild (Fall Seven ▸ Level) re-applies the art automatically if it was installed.
- Anything missing keeps its placeholder (shrine, torii, bell) or is simply skipped (trees, props).

**Seasons:** by default seasonal sprites follow the fall count, as on the concept board (untick **Fall Seven ▸ Art ▸ Seasons Follow Falls** to fix them to spring):
fall 0 = spring, 1 = summer, 2 = autumn, 3 = winter, repeating, and spring again on the lucky 8th attempt (from the 7th fall). It's visual only. Reinstall to apply.

## 6. Art QA checklist

- [ ] Check Supplied Art reports `ok` for every file.
- [ ] No halo or fringe against both the bright sky and the dark pit (view the sprite over both).
- [ ] The four seasonal trees overlay pixel-perfectly (toggle between them in the Scene view).
- [ ] The daruma reads clearly under the torii and in front of the shrine; the foreground branches never hide it.
- [ ] The bell and rope swing as one in the ending; the rope tassel ends about 0.4 u above the ground, within the daruma's reach.
- [ ] Colour and brush texture sit with the existing stone platforms and backdrop (no flat vector areas, no black outlines).
