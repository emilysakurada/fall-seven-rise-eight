# Art review (not imported by Unity)

Generated with Figma AI in the file **"Fall Seven Rise Eight – Environment Art"** (19 images, flat green/magenta backgrounds),
then cut out and fitted by `art_pipeline.py`.

- `preview/` — current results. **Shrine_Main and Torii_Gate are final (full resolution).** Everything else was built from
  256 px previews because Figma's Starter-plan tool limit stopped the full-resolution transfer; those look soft and are for layout approval only.
- `refs/` — the 19 previews, used to recognise each full-resolution export automatically.

## Getting the full-resolution files
1. Open the Figma file, press Cmd+A on the canvas to select all 19 image frames.
2. In the right panel under **Export**, add **PNG, 1x** and click **Export 19 layers**.
3. Save them into `ArtReview/figma_export/` (any file names).
4. Run: `python3 ArtReview/art_pipeline.py ArtReview/figma_export ArtReview/refs ArtReview/final`
   (or ask Claude to run it) → `ArtReview/final/` holds the Unity-ready PNGs and `review_sheet.jpg`.

Nothing is copied into `Assets/` until the art is approved.
