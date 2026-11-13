Fall Seven, Rise Eight — environment art (18 sprites)

Put this folder's contents into  Assets/FallSevenRiseEight/Art/Environment/
(so you get Art/Environment/Shrine, Props, Trees, Weather, Sky). Unity then sets everything automatically:
Sprite, 100 pixels per unit, the right pivot for each file, no mipmaps.

Then, in Unity:
  Fall Seven > Art > Check Supplied Art                        (checks sizes and transparency)
  Fall Seven > Art > Install or Update Environment Art         (bell, lanterns, seasonal trees)
  Fall Seven > Art > Install or Update Seasons                 (painted weather + seasonal skies)
Each asks to save the scene. Gameplay, repairs and checkpoints are not changed.

Shrine_Main.png and Torii_Gate.png (you already have them) go in Art/Environment/Shrine and Art/Environment/Torii
if you want the installer to place them for you.

If you place sprites by hand instead, use these pivots (Sprite Editor > Custom Pivot, normalized):
  Shrine_Bell     0.5, 0.967   (top: the hanging ring)       Lantern_Stone  0.5, 0.154  (ground line)
  Lantern_Paper   0.5, 0.143   (ground line)                 Tree_*         0.5, 0.04   (trunk base)
  Weather_*, BG_Sky_*  0.5, 0.5
Weather_*.png are 2×2 sprite sheets (four variants each) for particle Texture Sheet Animation.
BG_Sky_*.png are 1920×1080 opaque backdrops, the same size as the current far background.

Note: everything except the shrine and torii was made from 256-pixel previews (Figma's Starter-plan limit
blocked the full-resolution download), so it is softer than final art. Exporting the 19 frames from the
Figma file "Fall Seven Rise Eight – Environment Art" and running ArtReview/art_pipeline.py gives sharp versions
with the same names, sizes and pivots — just replace the files.
