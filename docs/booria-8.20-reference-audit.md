# Booria 8.20 reference audit (Dropbox installation)

This note records observations from the user's extracted Booria Carpet Designer installation in Dropbox. It is a compatibility reference, not a claim that the independent implementation is byte-compatible with Booria.

## Inspected reference files

- `Booria_Designer_Pro.ini` — application version 8.20 and persisted UI/print preferences.
- `Menu820.ini` — installed command identifiers.
- `Help/Version_Release_History.rtf` — version history.
- `Help/RobotuftHelp.chm` — extracted Robotuft help text.
- `Reports/*.fr3` — actual FastReport templates, including English/Persian color reports, indexed color reports, Talam layouts, and yarn production report.
- `Robotuft/*.brt` — eight sample Robotuft projects were present (Shaggy, SunFlower, Puzzle, Tiger, Handtuft, Butterfly).
- `Help/Booria Carpet Designer-Help.pdf` — English help PDF is present; its file size is above the Dropbox text-extraction limit, so it was not fully extracted in this pass.

No proprietary executable or DLL was run, patched, or reverse-engineered.

## Confirmed v8.20 print preferences

The `[CarpetPrintDefault]` section stores:

- `ColorPrinting=1`
- `GridLines=1`, `Ruler=1`
- `GridThin=4`, `GridThick=10`
- Independent `XGrid=10` and `YGrid=10`
- Independent density settings for X and Y (default values 38 in the saved profile)
- Top/bottom/left/right margins: 10.2 / 5 / 5 / 5
- `PrintinBlocks=1`
- `XRepeat=2`, `YRepeat=2`, `XOffset=10`, `YOffset=10`
- Area-based labels use B Yekan, 8pt, bold.
- Color-chip fields can independently show index, name, count, percentage, and RGB.

The separate `[CarpetPrint]` section stores the current dialog state; the defaults section is the better source for initial values.

The `[Print]` section separately stores normal design printing: fit-to-page, centering, aspect ratio, scale, header/footer visibility and alignment, font settings, and optional footer palette metadata (index, count, RGB, name, percentage).

### Other print dialogs

- `[Carpet Print Index]`: language, picture inclusion, options, marker visibility and spacing, count spacing, and font family/size/style/color.
- `[CarpetPrintRLE]`: color RLE enabled, cell size (`WHSquare=4`), independent margins, footer margin, preview type.
- `[Carpet Print Report]`: language, designer name, picture inclusion, comma-separated output.
- `[PrintPalette]`: format, border, index swatches, index, color name, RGB, HSV, count, percentage, used-color list/classic style, chip dimensions and spacing.

These are observed persisted settings. They do not prove every setting is exposed in every Booria build or that the independent implementation must reproduce every UI detail.

## Report templates found

The installation contains:

- `TalamEnglish.fr3`, `TalamEnglishA4.fr3`, `TalamEnglishA3.fr3`, `TalamEnglishLetter.fr3`, `TalamEnglishLegal.fr3`
- `ColorReportEnglishPortrait.fr3`, `ColorReportEnglishLandscape.fr3`
- `ColorReportFarsiPortrait.fr3`, `ColorReportFarsiLandscape.fr3`
- Indexed color report templates in English and Persian, portrait/landscape variants
- `YarnProductionReport.fr3`

Dropbox's text extractor returns only structural whitespace for the binary FastReport `.fr3` files. Visual previews are available in Dropbox, but template internals (field names, formulas, exact layout) have not yet been decoded. Therefore the exact Talim symbol mapping and report calculations remain unverified.

## Confirmed Robotuft/HITEX workflow from RobotuftHelp.chm

The help describes a multi-file HITEX machine format, not a single generic G-code file:

1. An `.INF` manifest lists the machine G-code filenames and the RGB color associated with each layer.
2. The manifest also records design width and height in millimeters, conversion ratio in mm/pixel, and layer count.
3. Each layer record includes G-code filename, RGB color, and layer name.
4. The import dialog allows layer inclusion, pen width for rasterization, and status checking for missing files. A value can be propagated from the first row to following rows.
5. Legacy INF files without per-layer colors can be loaded with a user-selected default palette, then layer colors can be reassigned.
6. The size tab can use dimensions from the INF file or recalculate dimensions from the G-code files. The conversion ratio is editable.
7. Auto-rasterize updates the preview as parameters change. Raster pen width affects gaps between vector strokes; horizontal and vertical flipping are available.
8. The result can be exported as a `.BRT` Robotuft project or opened directly in Robotuft.

The same help describes per-used-color vector layers, layer visibility/locking/naming, path graph playback, path optimization to reduce un-tufted travel, vector filters, node editing, vector fill spacing/offset, and vector printing/export.

This documents the historical HITEX workflow only. It does not authorize or validate machine output for any other controller. Controller-specific machine output remains out of scope until a real controller specification and safe test environment are supplied.

## Version boundary

The release history says v8.20 (10 April 2012) improved the main printing dialogs and Robotuft print dialog performance. It does not enumerate every current dialog option. Features identified in later release notes (for example v10.x print refinements) must not be retroactively described as confirmed v8.20 behavior.

## Consequences for this project

- Keep the independent print implementation's X/Y major grid defaults at 10 and preserve independent axis spacing.
- Keep print map, index, RLE, palette, and report outputs distinct; their saved settings differ.
- Treat Talim template layout as a reference to inspect visually before claiming exact output parity.
- Model HITEX as a manifest plus per-layer files, dimensions, mm/pixel ratio, color metadata, and rasterization/import workflow. Do not equate it with the current generic G-code exporter.
- Do not claim exact Robotuft optimizer equivalence based only on help text.
- Do not claim exact Booria binary format compatibility for `.BRT` without an authorized format specification or independently validated samples.


## Additional Robotuft print and vector-filter details

The extracted Robotuft help text also specifies the Robotuft vector print dialog:

- Vector appearance modes: masked, thin, and thick.
- Optional direction arrows, untufted travel moves, and contour order on the printed result.
- Configurable display of vector points.
- Optional page header, footer, and a customized background.
- Printer setup, including a print-to-file route that saves the result as an image file.

These Robotuft print controls are distinct from the main carpet map printer. The current independent vector print window supports path color/black selection, configurable line width, start markers, physical scale, and poster tiling; it does not yet reproduce all of the documented Robotuft vector-print presentation controls (direction arrows, untufted moves, contour order, point display, page header/footer/background, or image-file output).

The help text enumerates five Robotuft vector filters:
1. Cross contours, with an auto-repair option; intersecting shorter contours may be removed and intra-contour interfering nodes repaired.
2. Sharpen edges, to regularize distorted corners toward perpendicular shapes.
3. Remove extra nodes on straight lines.
4. Remove short segments below a user-specified length in millimeters.
5. Simplify vectors while preserving shape.

Filter operations report statistics and contour-length impact. The current implementation has independent geometry editing and simplification operations, but the help description alone is insufficient to claim algorithmic equivalence with these five Booria filters.

The Robotuft quick-start section further confirms that the X/Y design density is set before opening Robotuft and converted to mm/pixel. Its example uses 40 pixels per centimeter, yielding 2.5 mm/pixel. The conversion ratio is central to physical vector coordinates and should remain distinct from raster knot density or generic G-code feed settings.
