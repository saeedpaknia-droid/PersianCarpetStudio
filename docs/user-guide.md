# Persian Carpet Studio — Quick user guide

## 1. Start a project
1. Open a BMP or PNG image, or open an existing .pcstudio project. Source-image import is limited to 8,000,000 pixels to protect memory; resize larger images before importing.
- Display previews are downsampled to no more than 16 million pixels and 16,384 pixels on either side; the saved grid and full-resolution print/export data are not downsampled.
- Full-resolution bitmap exports are limited to 65,535 pixels per side and are rasterized in small tiles; oversized single-axis maps should use the paginated print workflow or be resized.
2. If the source is a photograph or contains too many colors, enter the desired knot-map width and height, choose a palette limit (usually 16–64 for a first pass), and select Convert image to knot map.
3. Save the project as .pcstudio before making extensive edits.

## 2. Edit knots and colors
- Choose a palette swatch, then use Knot pencil or Flood fill.
- Use Rectangle select to select a motif or region.
- The hex editor changes the selected palette entry everywhere it is used.
- Add a palette color to create another selectable yarn color.
- Remove selected color only works when no knot uses it.

## 3. Build borders and regions
- Select a motif with Rectangle select.
- Choose Top, Bottom, Left, and/or Right.
- Set motif gap, number of rows, and gap between rows.
- Use Place multi-row border pattern. The complete operation is one Undo step.
- In CARPET REGIONS, add a selected area as Medallion, Corner, Border, Motif, or Custom.
- Four-corner, four-side border, and inner-frame commands create semantic layout regions.
- Region suggestions are heuristic starting points. Inspect and adjust every suggestion manually.
- Region suggestions are heuristic starting points and are generated only for maps with at most 512 distinct colors. Convert raw photographs to a bounded 1–256 color weaving palette before asking the app to infer medallions, corners, or borders.

## 4. Resize
- Enter target knot dimensions.
- Leave Preserve physical carpet size checked to keep the approximate real-world width and height; the app adjusts horizontal and vertical density.
- Use nearest-neighbor resize for a straightforward exact-index resize.
- In CARPET REGIONS, choose a resize behavior for each selected region before applying Smart resize: Preserve aspect ratio keeps motif proportions; Fit to bounds stretches the region; Repeat pattern tiles in both directions; Independent uses the ordinary resize mapping; Repeat along long axis repeats a border strip along its longer source dimension while scaling its thickness. The selected policy is saved with the project.
- Smart resize now opens a side-by-side preview of the original and proposed map. Select Apply resize to commit it, or Cancel to leave the current map unchanged. Very large maps are sampled only for preview display; the actual result keeps exact palette indices.
- Region suggestions compare corner knot arrangements under reflections as well as color distributions and symmetry. They are still heuristic proposals, not trained AI, and should be reviewed before resizing.

## 5. Yarn and cost
- Calibrate each color from a real woven sample where possible.
- Enter grams per 1,000 knots, stock, waste allowance, and price per kilogram in the yarn profile manager.
- Calculate the estimate, then print the report to a printer or Microsoft Print to PDF, or export CSV for Excel.
- Estimated consumption depends on the calibration values you provide.

## 6. 3D preview
- Select Open 3D carpet preview. The view is sampled for responsiveness and is intended for visual inspection, not physical manufacturing simulation.

## 7. Windows package
- Open the repository's Actions page.
- Choose the latest successful Windows Desktop Package run.
- Download PersianCarpetStudio-Windows-x64. Run PersianCarpetStudio-Setup-win-x64.exe to install, or extract PersianCarpetStudio-win-x64.zip and launch PersianCarpetStudio.Desktop.exe.
- The installer is not code-signed, so Windows SmartScreen may show a warning.

## 8. Print a large carpet map
- Open the print preview from the print tools. Large maps are divided into poster-style tiles across multiple pages; each page shows its row/column position and page number.
- Use the preview's page navigation to inspect the complete layout before printing.
- Select Print / Save as PDF, choose a printer, or select Microsoft Print to PDF in the Windows printer list. Check the paper size and scaling options in the Windows print dialog before confirming.
- The original knot grid is not resized or modified by print tiling; the tiles are only a page layout for output.

## 9. Project-file limits and recovery
- A saved .pcstudio project supports up to 40,000,000 knots, up to 40,000,000 exact RGBA palette entries (bounded in practice by the 512 MiB file limit), and a file size of up to 512 MiB. The in-memory knot grid enforces the same 40-million-knot ceiling before allocation; the separate BMP/PNG import limit is 8 million source pixels. The 256-color limit applies to the converted weaving palette, not to an imported source image.
- Color analysis keeps the exact number of used colors, while detailed color rows are limited to 512 at a time. Yarn-profile editing and yarn estimates require complete per-color details; reduce imported photographs to a 1–256 color weaving palette when more colors are present.
- Frame-band and side-thickness analysis use bounded sparse histograms; they support at most 512 distinct colors in the sampled areas. Convert a raw photograph to a weaving palette before asking the app to infer frame geometry.
- When a project exceeds one of these limits, saving or opening is rejected with a clear validation error. Saving writes to a separate temporary file and only replaces the previous project after serialization and disk flush succeed.
- Keep a separate backup before major design changes. The application does not silently reduce grid resolution or merge palette colors to fit these limits.

## 10. Experimental AI resize

- The Windows installer and portable ZIP include the latest successful checksum-verified model artifact when one is available. When bundled, the editor detects it automatically and no separate download is required.
- For a package without a bundled model, open the repository's Actions page, download `experimental-carpet-reconstruction-onnx` from a successful **Train experimental palette-index ONNX model** run, and extract the ONNX file and JSON manifest into the same folder. In the editor, enter the target knot dimensions and select **Experimental AI resize (ONNX)**, then choose the manifest.
- A progress window remains available while the CPU model runs. Select **Cancel reconstruction** to request cancellation; ONNX Runtime is asked to stop its active inference. A cancelled operation leaves the active carpet map unchanged.
- When inference finishes, compare Original, Nearest-neighbor baseline, and Experimental AI result. Select **Apply AI result** only after reviewing the differences; Cancel keeps the source map.
- This is an experimental self-supervised model, not a production-quality general carpet reconstruction system. Its reported gain over nearest-neighbor is small and was measured on synthetic downsampling of one held-out design. It does not prove reliability on arbitrary carpets.
- The current full-frame CPU limit is 2,000,000 output knots and 40,000,000 palette logits. Tiled AI inference is not implemented.
