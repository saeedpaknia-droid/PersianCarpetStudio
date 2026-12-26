# Booria 8.20 reference audit (Dropbox installation)

This note records observations from the user's extracted Booria Carpet Designer installation in Dropbox. It is a compatibility reference, not a claim that the independent implementation is byte-compatible with Booria.

## Inspected reference files

- `Booria_Designer_Pro.ini` — application version 8.20 and persisted UI/print preferences.
- `Menu820.ini` — installed command identifiers.
- `Help/Version_Release_History.rtf` — version history.
- `Reports/*.fr3` — actual FastReport templates, including English/Persian color reports, indexed color reports, Talam layouts, and yarn production report.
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

## Version boundary

The release history identifies the introduction of Print Vector in v6.20, Print Carpet Indexes/RLE in v6.26 (vertical/horizontal variants in v6.27), and Print Carpet Report/TALAM in v6.02, with Talim changes also listed in v7.12. The history also records later print refinements. Features identified only in later release notes (for example v10.x print refinements) must not be retroactively described as confirmed v8.20 behavior.

## Consequences for this project

- Keep the independent print implementation's X/Y major grid defaults at 10 and preserve independent axis spacing.
- Keep print map, index, RLE, palette, and report outputs distinct; their saved settings differ.
- Treat Talim template layout as a reference to inspect visually before claiming exact output parity.
- Keep report and Talim output independent and document any unverified symbol mapping or layout assumptions.
- Do not claim exact Booria binary format compatibility without an authorized format specification or independently validated samples.
