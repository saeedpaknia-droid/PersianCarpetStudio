# Booria compatibility review and implementation plan

Date reviewed: 2026-12-25

## Evidence reviewed

The supplied `Carpet_Designer.zip` contains 641 archive entries (about 80.8 MB uncompressed), including:

- `Booria_Designer_Pro.exe` (7,378,944 bytes), PE32 x86 native Windows executable. It has no CLR runtime directory, a `.protect` section and stripped symbols; it is not a managed .NET assembly that can be meaningfully inspected with a normal .NET decompiler.
- `PathOptimizer.dll` (PE32 x86), whose exports include `LKHOptimizer`, `fnLinKern`, and `nLinKern`; its static strings include Lin-Kernighan implementation source-unit names. This is strong evidence that the bundled optimizer is based on a Lin-Kernighan/TSP path-ordering family, although the exact proprietary modifications and quality cannot be proven from symbols alone.
- `Skeleton.dll` (PE32 x86), exports `Get_Skeleton`, `Get_Offset`, `Get_CenterLine`, `Free_All`, `Free_Offset_Result`, and `Polygon_Orientation`.
- `OffsetPolygon.dll` (PE32 x86), export `GetFastOffsetPolygon`.
- English help (266 pages) and Persian help (300 pages). Both describe product version 6.20 and are dated August 2008. The installation also includes a `Menu820.ini` and 8.20-oriented configuration, so the manuals are not proof that every current 8.20 detail is identical.
- The package contains large libraries of image motifs, brushes, palettes, color dictionaries, color schemes, simulation textures, border samples, Robotuft examples, report templates, and configuration data.

The native executable/DLLs were not executed. No source project or symbols sufficient to recover the proprietary implementation were found in the archive. We do not copy proprietary implementation code or redistribute those binaries without a suitable license. The features and observable data formats documented in the supplied materials are being reimplemented independently.

## Comparison with this repository

This table is based on source files in `work/carpet-training-dataset-pipeline` (Core, Application, Desktop, and tests), not on UI screenshots.

| Booria capability (documented/observed) | Existing PersianCarpetStudio implementation | Assessment |
|---|---|---|
| Pixel/knot-accurate indexed map editing | `KnotGrid`, `CarpetDocument`, `PaletteIndexRasterizer`, WPF knot editor, undo/redo, flood fill, clipboard and selection | Present; our model is strongly typed and validates palette references. |
| Mirror, symmetry, repeat, rotate, border wizard | selection transforms and `CarpetFrameBandRepeater`; semantic regions and frame-band detection | Present; our frame repeat has explicit confidence/layer/overlap safeguards. |
| Palette edits and color usage reports | `CarpetPaletteEditor`, `CarpetAnalyzer`, indexed palette model, `CarpetColorHarmonyGenerator`, `CarpetColorDictionary`, Hungarian Lab palette transfer | Present; creel ordering remaps knot indices, yarn profiles and stock movements. |
| Resize, resample, quality comparison | `CarpetResizer`, `SmartCarpetResizer`, `CarpetResizeQualityAnalyzer`, resize preview windows | Present; four-corner projective perspective correction has now been added. |
| Semantic regions | `CarpetRegionDetector`, region editing and per-region resize policies | Present; not equivalent to a general-purpose raster selection/masking system. |
| Printing and production information | print preview/PDF, yarn consumption, inventory ledger, purchase planning, density and reports | Present in substantial part; Booria-specific TALAM/legacy report formats are not established. |
| 3D carpet preview | `Carpet3DPreviewWindow` and mini 3D preview | Present as relief preview; it is not the same as a material/room simulator. |
| RoboTuft raster-to-vector conversion | `CarpetVectorizer`, `CarpetVectorPathEditor`, SVG and generic G-code exporters | Present as an independent indexed-map vectorization and path-editing pipeline. |
| Polygon offset / centerline / skeleton tools | polygon offset, Zhang-Suen skeletonization and centerline approximation | Present; geometry robustness and parity with vendor-specific implementations still require benchmarking. |
| Path optimization and untufted travel-time estimate | `CarpetToolpathOptimizer` with greedy, 2-opt and bounded 3-opt local search | Implemented as an independent baseline; not claimed equivalent to Booria's Lin-Kernighan family optimizer. |
| Pile / loop / double-pile color combiner | `CarpetPileLoopCombiner` | Present as indexed visualization/pattern composition; not a physical loom or UCL reconstruction. |
| Float inspection/repair | `CarpetFloatAnalyzer` | Present; detects horizontal/vertical runs and supports copy-safe replacement. |
| Cross-planting frames and report | `CarpetCrossPlantingAnalyzer` | Present as frame-wise color-count reporting; plant-slot allocation and scheduling remain incomplete. |
| Creel map / yarn-position mapping | `CarpetCreelMap` | Present; ordered palette remap preserves grid, yarn profiles and stock movements. |
| Color harmony, color dictionary and saved schemes | `CarpetColorHarmonyGenerator`, `CarpetColorDictionary` | Present; vendor's complete swatch catalog and wheel UI not replicated. |
| Point-paper removal, spot cleanup, neighborhood filters, thinning | `CarpetPointPaperRemover`, `CarpetEdgeDetector`, spot cleanup, neighbor filter and `CarpetSkeletonizer` | Partial; clone, airbrush and selection-mask filters remain open. |
| Gradient, airbrush, curves, enhanced text and vector edit tools | gradient generator, vector path editing and production cleanup | Partial; airbrush, clone, curve editing, advanced text and warp/weft tools remain open. |
| Carpet-in-room / material simulation | `Carpet3DPreviewWindow` | Partial; geometric relief exists, physical yarn/pile/loop materials and room placement remain open. |

## Implementation decisions

1. Preserve the existing knot-grid and palette-index architecture. Production operations must not silently convert exact indexed knots to arbitrary RGB values.
2. Add vector paths as a separate domain representation; keep source raster/knot maps unchanged until the user explicitly applies a result.
3. Expose vectorization as outline and scanline-fill operations; add a path optimizer that reports both travel distance and production-time estimates using the carpet density.
4. Add independent production-analysis services for floats, creel mapping, pile/loop visualization and cross-planting reports.
5. Add palette harmony generation without silently changing the currently open document.
6. Keep every operation deterministic and testable in Core. Desktop UI integration and machine-specific exporters follow after the Core behavior is covered by tests.
7. Do not integrate the supplied x86 native DLLs directly: they are proprietary binaries with no supplied redistribution/license terms, and they do not match the repository's .NET 8 x64 desktop deployment. Do not infer native function signatures from export names alone.

## Important limits of the comparison

The help manuals are historical version 6.20 manuals. The installed 8.20 configuration, native DLL metadata and bundled resources provide additional evidence, but they do not expose the implementation algorithms or prove performance quality. Where this review says "missing", it means no matching implementation was found in the reviewed repository source, not that no future or unreviewed branch contains it.


## Implemented after the initial gap analysis

The following independent implementations have since been added to the branch and connected to the desktop production tools window:

- Indexed raster-to-vector: connected-component contours, outline/fill modes, horizontal/vertical scanlines and angled zigzag strokes.
- Generic SVG and generic metric G-code output. G-code is deliberately not machine-ready and contains no device-specific needle, yarn, tension, Z-axis or homing sequence.
- Greedy travel ordering, open-path reversal, closed-loop start rotation, bounded 2-opt and bounded 3-opt. This remains a deterministic local-search baseline, not equivalent to Booria's Lin-Kernighan family optimizer.
- Polygon offset with bounded miter/bevel joins and rejection of collapsing/self-intersecting results.
- Zhang-Suen skeletonization and centerline approximation.
- Perspective correction by projective homography with indexed nearest-neighbour sampling.
- Float detection for horizontal and vertical runs and copy-safe replacement.
- Pile/loop pattern composition; palette ordering by creel slot with grid/yarn-history remapping.
- Cross-planting frame color-count report.
- Linear-light sRGB gradients, standard color harmony, named-color dictionary matching and map spot/neighbor cleanup.
- Text interchange for Booria `.pal` and `.bcd` and metadata-only import for `.brd`.

## Remaining parity work and verified independent equivalents

The original gap list below is updated to distinguish completed independent implementations from proprietary behaviors that cannot be claimed without Booria source, schemas or production benchmarks.

1. **Path optimization:** greedy ordering, bounded 2-opt/3-opt and Or-opt chain relocation are implemented with production-time estimates and UI reporting. This is a stronger deterministic local-search pipeline, but it is not claimed to be a byte-for-byte or algorithmically identical Lin-Kernighan/LKH implementation. Benchmarking on representative large carpet jobs remains necessary.
2. **Vector editing:** node add/move/delete, reverse, split/join, simplification, endpoint graph analysis, manual open/closed polylines, outline/fill, scanline and approximate nested-contour fill are available. Mouse-driven freehand capture is now available in the WPF vector tab; connected contour-spiral fill is now available as one continuous open path; exact Booria winding semantics and machine-specific path quality still require benchmark comparison.
3. **Machine-specific output:** excluded at the user's request. Generic G-code and controller-neutral geometry profiles remain review/interchange only.
4. **Textile semantics:** per-knot Pile/Loop/DoublePile surface profiles, yarn family, diameter, roughness, sheen, pile direction and pressure-compression approximation now feed 3D relief and room previews. This is an independent material/geometry model, not a reconstruction of proprietary UCL definitions or calibrated fiber/loom mechanics.
5. **Float repair:** explicit-color, neighbor-majority and nearest-perpendicular-boundary repair are implemented and exposed in the WPF UI. Repair uses a snapshot and creates a copied grid.
6. **Cross-planting:** frame analysis, conflict-graph plant-slot assignment, per-frame schedule and validated CSV production report are implemented. The slot coloring remains a deterministic heuristic, not a proof of globally minimum plant count or a real machine schedule.
7. **Booria libraries and artwork:** documented text .pal and .bcd exchange and .brd metadata exchange are supported. Raster PNG/BMP/JPEG/TIFF images can be quantized into indexed motifs with CIE Lab and Floyd-Steinberg dithering, then saved in the local motif catalog. Undocumented proprietary binary project/brush/texture/report/motif containers remain unsupported until lawful schemas or representative files are available.
8. **Color tooling:** palette transfer with Hungarian CIE Lab assignment, harmony generation, color dictionary matching and palette management are implemented. The vendor's complete proprietary swatch database and exact wheel presentation are not reproduced.
9. **Material and room simulation:** physical knot-density conversion, rug placement/rotation/clearance, room floor/walls, yarn appearance and pressure-compressed pile geometry are implemented. The scene is not a photorealistic renderer with calibrated light transport, furniture or fiber-level dynamics.
10. **Raster cleanup:** point-paper removal has automatic scan-line-based paper-color suggestions; spot cleanup, neighborhood filters, user-defined wildcard pattern filters, conditional replacement, edge detection, airbrush, clone stamp, Magic Wand and polygon/lasso selection are present. Exact vendor filter thresholds and warp/weft production semantics are not documented and are not claimed identical.

## Validation status

Historical baseline: GitHub Actions run `51818249039` on commit `fdfa83f497fa34b5e837a42778cb6e221d9801f6` passed 421/421 tests. The latest verified implementation and documentation milestone is recorded at the end of this file; each subsequent code change is revalidated by GitHub Actions.


### Additional parity tools added after that update

- Spiral-style nested contour fill (an approximate contour-spiral path, not a controller-specific winding implementation).
- Vector path editing: add/move/delete nodes, reverse, split/join open paths and Ramer-Douglas-Peucker simplification. Closed-contour simplification preserves the seam and falls back to original geometry if it would collapse.
- Palette transfer uses a rectangular Hungarian assignment in CIE Lab to map every old color to a unique imported palette slot. It remaps all knot indices, yarn profiles and inventory movements, and reports mean/maximum Delta E 1976. A one-to-one mapping is required to avoid silently merging yarn definitions.
- Border metadata export was added alongside the parser.
- Toolpath ordering now includes bounded 3-opt after greedy construction and 2-opt. It remains a limited local-search baseline and not a Lin-Kernighan implementation.
- Perspective correction is available from the desktop production tools window.


- **Point-paper/scan-line cleanup:** detects explicitly selected paper-color rows and columns by coverage ratio, then replaces marked knots by votes from the nearest unaffected non-paper neighborhood. This is available in the desktop production tools. A scan-line coverage analyzer now ranks likely paper palette colors; the user explicitly confirms the suggested color before removal.


## Latest extension: controller-neutral machine geometry profiles

- Added `CarpetMachineProfile` for named geometry configuration, origin offsets, X/Y axis reversal, work-envelope dimensions and stitch feed rate.
- Added a profile-aware generic G-code export overload with pre-export work-envelope validation.
- Exposed the profile fields in the WPF production tools export workflow.
- This is not a vendor controller driver and does not emit needle, yarn, tension, Z, clamp or homing commands.


- **Perceptual edge detection:** `CarpetEdgeDetector` compares adjacent palette colors in CIE Lab (Delta E 1976), optionally includes diagonal neighbors, and creates a separate two-color indexed edge mask. The WPF cleanup tab exposes the threshold and output palette slots.


- **Machine profile persistence:** machine geometry settings now have a versioned JSON format with strict parsing and validation. The WPF production tools can load/save profiles and apply them to generic G-code export. Controller dialect commands remain intentionally out of scope until an actual machine/controller model and safe validation target are supplied.


- **Cross-planting slot planner:** added deterministic conflict-graph coloring so palette colors that occur in the same frame are assigned different plant slots, while colors that never co-occur can reuse a slot. The WPF Cross Planting tab now reports both per-frame color counts and the required/available plant slots. The planner is a heuristic and does not claim an optimal schedule.


## Print-map expansion

The previous print preview used fixed 1,500 × 1,900 pixel crops and scaled each crop into a fixed image box. That was not a dependable physical-scale print workflow. It has been replaced on this branch with:

- A Core print-layout planner that converts knot density (knots per 7 cm) into physical millimeters per knot.
- A4 and US Letter paper presets, portrait/landscape, 1–1,000% print scale and configurable poster-page overlap.
- Deterministic page tiling with page/row/column labels, source knot offsets and overlap metadata; page count is bounded to 10,000.
- Optional knot-grid overlay, with automatic coarser grid intervals on very large tiles to avoid excessive vector geometry.
- An optional color legend with palette index, swatch, RGB hex, exact knot usage and percentage; detailed legend is omitted with an explicit notice if the analyzer's 4,096-color detail limit is exceeded.
- The map is printed at the configured physical knot scale rather than being stretched to a fixed preview rectangle.

The printer dialog still controls the actual device/PDF destination. A physical ruler test on the target printer is required before using a printout as a production template; printer-driver scaling such as “fit to page” can change the physical scale.


### Per-sheet production print report

- Added exact CarpetPrintTileAnalyzer statistics for each poster page, counting only the palette indices inside that page's crop.
- The print preview can show a compact per-page color table with swatches, palette indices, knot counts, percentages and RGB hex values. This lets a weaver prepare yarn for each physical sheet rather than relying only on the whole-carpet legend.
- Added A3 paper preset and adjustable print margins alongside A4 / Letter, portrait / landscape, scale and overlap controls.
- Added tests for crop-local color accounting, percentages and out-of-map tile rejection.

- Every poster sheet now includes a nominal 50 mm calibration ruler. Before production use, print at 100% / actual size and measure this bar; adjust printer-driver scaling if it is not exactly 50 mm.


### Booria print-workflow parity expansion

An additional WPF print workspace is now available from the existing print preview. It implements these independent print workflows:

**Version boundary and historical feature introduction:**

- **Booria 8.20:** the public 8.20 changelog entry specifically records a major printing-dialog performance improvement (reported as 4–5× faster), but does not enumerate every dialog option. The archive's supplied help is historical v6.20 material, so it cannot prove the exact 8.20 screen layout or all later additions.
- **Before 8.20:** the release history says Print Vector was added to Robotuft in v6.20; Print Carpet Indexes and Print Carpet RLE dialogs were added in v6.26, with portrait/landscape controls in v6.27; Print Carpet Report and TALAM printing dialogs are listed from v6.02, with further Tallam changes in v7.12. These are legacy workflows relevant to an 8.20 comparison, but exact rendering, code tables and page rules still need real examples. The TALIM/TALLAM controls are also described in EFAB/eDesigner documentation: weaver count, block size, row checkpoints and offset; output uses color symbols with knot counts.
- **v10.1 (later than 8.20):** Divider Lines by block count, divider color/thickness, margin and header/footer enhancements, and a grid-line thickness setting up to 30 px are listed. Double Workers for Color List and Swatches is listed as Pro+ only.
- **v10.45 (later than 8.20):** Print Mask for masking colors and indices with TIF output, Half Grid on the Grid Lines tab, and Persian numbers on the Point Paper tab are listed. These are implemented here as newer-generation additions, not as verified 8.20 behavior.

The current implementation is a clean-room functional approximation. A feature name in a release note does not establish exact UI semantics or file compatibility; the actual 8.20 dialogs and generated output must be compared before claiming one-to-one parity.

- **Print Mask:** select one or more palette indices, optionally invert the selection, preview a black/white 8-bit mask, and save it as LZW-compressed TIFF.
- **Print Carpet Indexes:** render every knot as its palette index over a palette-colored cell background, with configurable page rows/columns and portrait/landscape page orientation. This is a new independent paginated table, not a byte-compatible reproduction of Booria's legacy dialog.
- **Print Carpet RLE:** produce a row-major run-length report containing row, start column, run length, palette index and RGB color, with portrait/landscape page orientation. This defines a readable report representation, not Booria's proprietary file format.
- **Point Paper / Persian numerals:** optionally label knot coordinates at a configurable interval using Persian digits; the map can also be printed in Gray8 grayscale rather than color.
- **Grid lines:** configurable color and thickness (1–30 px), converted to physical knot-space line width for print output; major/minor/half-grid lines use different relative weights.
- **Half Grid:** optionally draw horizontal and vertical mid-cell guide lines; this is an independent interpretation of the named Booria option and still needs visual comparison against a Booria sample.
- **Divider lines:** split the map into a configurable number of row/column blocks and set divider color and physical print thickness. This is a later v10.1 feature target, not verified as part of 8.20.
- **Header/footer:** configurable text templates support carpet name, page number, total pages, tile row and column. The richer edit-time header/footer options are documented in v10.1, so exact parity with v8.20 is not claimed.
- **Palette print:** Classic, Color List and Swatches reports.
- **Carpet report:** physical dimensions, density, total knot count, per-color counts and calibrated yarn usage/stock/purchase estimates.
- **Print Vector:** a separate vector-print window renders existing vector paths with palette colors or black lines, optional start markers, physical knot scale, overlap and multi-page clipping.
- **Talim/Tallam:** generates UTF-8 text with symbol + knot-count runs, a palette key, configurable number of weavers, block size, deterministic block-size offset and row checkpoints. Each row is split into contiguous column bands for the selected number of weavers; this partitioning rule is our explicit independent interpretation, not a verified Booria algorithm. The symbol map can be edited per palette index; default A…Z, AA… symbols are placeholders, not Booria's glyph codebook.
- **Double Workers:** not yet implemented; the exact Pro+ palette-print layout is still unverified.

Core operations have tests for mask generation, inversion, index page planning, RLE encoding, Persian numeral conversion, palette counts and Talim run grouping, worker partitioning, block-size offset determinism, checkpoints and custom symbols. The advanced WPF window builds in the .NET CI; actual printer output, TIFF compatibility with downstream software, Persian font rendering, Talim codebook matching and physical 50 mm scale remain subject to Windows/printer validation.

The documented feature names were cross-checked against public Booria/eDesigner version history and product material. TALIM parameter behavior is informed by the EFAB/eDesigner Talim guide (https://alternativetechnology.zendesk.com/hc/en-us/articles/28935453215257-Talim). This is a clean-room reimplementation: its Index, RLE and Talim text representations are not asserted to be byte-for-byte compatible with Booria internals.

**Still open / intentionally not guessed:**

- **Talim/Tallam:** Added `CarpetTalimEncoder` and a WPF tab that exports UTF-8 text. It groups horizontal color runs as symbol + knot count, supports configurable weaver count, block size, deterministic randomized block-size offset, row checkpoints and user-supplied palette-index-to-symbol mappings. The default codebook uses A…Z, AA… as placeholders. This implements the documented shape of the workflow, not Booria's exact proprietary symbol glyphs or exact segmentation/offset algorithm; a Booria 8.20 sample output and its codebook are still required for one-to-one parity.
- **Print Vector** is now implemented as independent vector-path print output. Booria lists this dialog from v6.20 under Robotuft, but exact Paint Options semantics and page rendering remain unverified. This does not implement any Robotuft/HITEX machine dialect or controller command generation.
- **TALAM/Tallam:** Booria lists a specialized print dialog from v6.02 and enhancements in v7.12. The current UI does not yet encode it: the required official symbol/code tables and reference printout are not available in the accessible extracted content.
- **Double Workers** is described in some Booria Pro+ palette-print variants; the exact meaning/layout and a reference sample are still needed before claiming parity.
- Exact print-dialog layout, page break rules, proprietary print files and mask semantics require comparison with a real Booria print sample.

### Float inspection controls

- The production Float tab now lets the operator inspect horizontal and vertical runs together, or restrict analysis to horizontal-only / vertical-only directions.
- This exposes the direction filter already supported by the Core analyzer instead of forcing both directions in every inspection.
- Repair remains a separate explicit action and creates a copied grid; the original document is not modified in place.



### Per-knot Pile / Loop surface model

- Added `CarpetSurfaceSimulator` as a Core service that resolves every indexed knot to a physical surface category (Pile, Loop or DoublePile) and a configured pile/loop height in millimeters, plus backing thickness.
- The result contains a per-knot height map, per-knot surface-kind map, min/max/average surface height and exact palette/material coverage counts.
- Every used palette entry must have a valid explicit profile; missing profiles, mismatched palette indices, invalid surface categories and out-of-range/non-finite heights are rejected rather than guessed.
- The simulator is deterministic and does not mutate the source knot grid.
- This is a geometry/material input model for the next 3D rendering stage. It is not yarn-fiber physics, a loom simulator, or proof of physical double-pile behavior.
- Added tests for Pile/Loop/DoublePile height mapping, coverage totals, min/max height, missing profiles, invalid values and source immutability.
- Implementation commits: `8142917331df170306d03e88292e10fab0c3e32f` and `2d89febbdc6c11579f8affdfd8ee4ba1126225ef`.
- The per-palette WPF profile editor and 3D preview integration are now connected; CI passed for the UI wiring on the validated commit.


### Multi-layer Border Wizard

- Added `CarpetBorderWizard` to create up to 32 ordered rectangular color bands on a copy of the indexed knot grid.
- Supports any combination of top, bottom, left and right sides, independently selected palette colors and optional preservation of corner regions for partial frames.
- Rejects invalid palette indices, invalid side flags, empty/oversized layer lists and bands that consume the map dimensions.
- The WPF production-tools tab exposes three editable layers, per-layer width and color, side selection and corner preservation.
- This is a geometric band builder. It does not yet synthesize ornamental border motifs or automatically design bespoke corner ornaments.

### Indexed motif tiling and repeat

- Added `CarpetPatternRepeater` to tile the active indexed map into a larger design with 1–64 columns and rows.
- Supports horizontal/vertical knot gaps, explicit gap palette color, alternating horizontal/vertical mirroring and half-motif-width staggering on alternate rows.
- Copies palette indices exactly, validates all source indices against the active palette and never mutates the source grid.
- Added tests for exact tiling, both mirror axes, explicit gaps, staggered rows, invalid counts and invalid palette indices.
- Integrated a WPF “تکرار نقش” tab into the production tools so the operator can build the repeated map from the active document.
- This treats the current document as the motif source; a persistent searchable motif-library browser and dedicated motif asset format remain future work.


### Persistent reusable motif library

- Added versioned `PersianCarpetStudio.Motif` JSON persistence (`.pcmotif.json`) containing motif name, dimensions, exact RGBA palette and indexed knot cells.
- Added strict format/version, dimensions, cell-count, palette-index, filename-safe name and payload-size validation; the format is capped at 4 million knots and 64 MB.
- The WPF motif tab can save the active map as a named motif, load a previously saved motif, or switch back to using the active map as the repeat source.
- On load, exact RGBA colors are matched against the active document palette; missing colors are appended (up to 256 total) and motif cell indices are remapped without changing visual colors.
- Repeating a loaded motif preserves yarn material profiles and stock movements. Old semantic regions are intentionally not carried into the newly tiled geometry because their coordinates no longer describe the repeated map.
- This is a local single-file motif library format, not yet a searchable thumbnail catalog or a bundled cloud/shared collection.


### Saved motif placement on carpet borders

- Added `CarpetMotifBorderPlacer` to lay a previously loaded indexed motif into selected top, bottom, left and/or right border strips without rescaling its knot geometry.
- Top/bottom strips repeat across the carpet width; left/right strips rotate the motif orientation so the motif's height becomes the repeat period.
- Supports a starting phase offset, alternating mirrored repeats, and optional preservation of top/bottom corner ownership when side strips are also selected.
- Added Core tests for top/bottom tiling, rotated side placement, corner precedence, phase/mirror behavior, invalid palette indices and border dimensions.
- Added controls to the WPF Border Wizard tab. The user first loads a named motif in the motif-library tab, then selects sides and placement options. The operation retains the active document palette and knot dimensions.
- Motif placement uses exact palette indices after the motif-library loader has remapped its RGBA colors to the active document palette. It does not scale or invent ornamental corner artwork.
- Latest CI for this change is pending; do not treat the feature as validated until the workflow completes.


## تکمیل گوشه‌های تزئینی نقش

- موتور مستقل `CarpetMotifCornerPlacer` اضافه شد تا نقش اندیس‌دار ذخیره‌شده را در یک یا چند گوشهٔ نقشه قرار دهد.
- چرخش ۰/۹۰/۱۸۰/۲۷۰ درجه و آینه‌سازی افقی و عمودی بدون نمونه‌برداری مجدد و بدون تغییر مقیاس گره‌ها پشتیبانی می‌شود.
- ابعاد پس از چرخش بررسی می‌شود؛ نقش خارج از نقشه یا دو گوشهٔ روبه‌روی هم که هم‌پوشانی ایجاد کنند رد می‌شوند.
- رابط WPF در زبانهٔ Border Wizard به انتخاب گوشه، زاویهٔ چرخش و آینه‌سازی مجهز شد.
- آزمون‌ها: چهارگوشه و حفظ مرکز، چرخش/آینه‌سازی دقیق و اعتبارسنجی پالت/ابعاد.
- این قابلیت یک جای‌گذار هندسی برای نقش دلخواه کاربر است؛ تولید خودکار نقش اسلیمی اختصاصی یا استخراج artwork باینری Booria محسوب نمی‌شود.


## Continued parity implementation — 2026-12-26

The following work is now implemented on `feature/bod-parity-toolpath` and is undergoing CI validation:

- **Toolpath local-search extension:** bounded Or-opt chain relocation (moving and reversing chains of up to three paths) is added after greedy, 2-opt and 3-opt. It can be disabled and is limited to 128 paths for predictable runtime. The WPF optimizer reports when Or-opt made an improvement. This is a stronger independent local-search solver, but is still not represented as a proven Lin-Kernighan/LKH clone.
- **Physical yarn/material model:** each palette material can now specify fiber family (wool, silk, cotton, synthetic or blend), yarn diameter, surface roughness and sheen, compression modulus, maximum compression ratio and pile direction. The surface simulator accepts an applied pressure and computes a deterministic compressed pile-height estimate; it validates all material parameters and returns the material profiles used. This is an engineering preview model, not a calibrated fiber/contact mechanics solver.
- **Room placement model:** `CarpetRoomSceneSimulator` converts knot density to physical carpet dimensions, rotates the rug in room coordinates, checks room boundaries and clearance, and reports floor coverage and corner coordinates.
- **Room visualization:** the WPF editor now has a separate “نمایش فرش در اتاق” action. It renders a room floor/walls, physically scaled carpet placement, palette materials and user-selected pressure/roughness/sheen. The room is automatically sized to accommodate the carpet with a margin. The scene is a geometric presentation, not a photorealistic lighting or furniture simulator.
- **Raster library import:** PNG/BMP/JPEG/TIFF motifs can be imported as indexed knot maps against the active palette using CIE Lab nearest-color matching and optional Floyd–Steinberg dithering. Transparency is composited against a configurable (default white) background; image dimensions and memory use are bounded. The imported motif becomes the repeat/border source without mutating the open design.
- **Booria text interchange remains available:** documented plain-text `.pal` and `.bcd` exchange and metadata-level `.brd` exchange are supported. Proprietary binary library/database formats remain unsupported unless their structures are documented or lawful sample files can be reverse-engineered without executing vendor binaries.

### Current exclusions

- Machine-specific controller dialects, needle/yarn/tension/Z-axis/homing macros and actual device commissioning are excluded at the user's request.
- No exact compatibility claim is made for proprietary Booria project, brush, texture, report or binary motif containers whose schemas are not established.


- **Room placement controls:** a WPF options dialog now lets the user enter room width/length, wall height, rug center coordinates, rotation, rug thickness and wall clearance. The Core layout validator rejects placements that extend beyond the room.
- **Persistent raster imports:** an imported raster motif can now be saved directly into the local `.pcmotif.json` catalog; the save action uses the selected/imported motif source rather than silently saving the currently open carpet.
- **Import safety:** the WPF image loader checks dimensions and the four-million-knot limit before allocating RGBA conversion buffers.


### Additional design and production controls — 2026-12-26

- **Manual vector polylines:** the RoboTuft vector tab now accepts an ordered list of knot-coordinate points and creates an open centerline or closed contour, with bounds and minimum-vertex validation.
- **Float repair choices:** float repair now offers explicit palette replacement, snapshot-based neighbor majority and nearest perpendicular-boundary color. Diagonal neighbors can be enabled/disabled for majority repair; all strategies produce a copied grid and leave the source unchanged.
- Core float repair strategies, selectable WPF repair modes and their regression tests are integrated. The latest extended build validates these UI changes together with the other production tools.


### Mouse-driven vector path capture — 2026-12-26

- Added a dedicated WPF polyline drawing window to the vector tool workflow.
- Left-click adds snapped knot-coordinate vertices; right-click or the finish button commits the path.
- Supports open centerlines and closed contours, palette-color selection, point undo and clear.
- The captured path is added to the same vector-path collection used by graph analysis, node editing, path optimization and SVG/DXF export.
- Mouse-capture UI is included in the validated PR head; left-click, right-click finish, palette selection, undo and clear are available.


### Verification — current extended implementation

- Commit `5cf35b74ff71b604434d44bdc81bafc3de05790f` passed PR workflow [#51847994498](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51847994498).
- Release solution build succeeded with 0 warnings / 0 errors; **606/606 Core tests passed**.
- This validation includes room placement and 3D room preview, material/pressure controls, mouse vector drawing, float repair strategies, paper-color inference, and scalable CIE Lab raster import.


### Connected contour-spiral fill path — 2026-12-26

- Added a new vector fill direction that erodes a connected indexed region into nested boundary rings, chooses the nearest next ring start, and links the rings into one connected path using A* connectors constrained to the original indexed region (not straight chords across background).
- Existing NestedContours mode still emits separate closed contours; ContinuousSpiral emits one connected path for multi-ring regions and preserves a closed path for a single ring.
- Exposed the new mode in the Persian vectorization tab and added tests for connectivity, bounds, closure and source immutability.
- Exact current head `419e46aed57e9da82e15ae2089e72cb3358107a5` passed PR run [#51848404162](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51848404162): Release build 0 warnings / 0 errors; **608/608 tests passed**.


### Verification — region-safe continuous contour spiral

- Exact PR head `26b3e66381284a89056ac3ebd2d4f376aa5586ee` passed PR workflow [#51848876632](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51848876632).
- Release solution build succeeded with **0 warnings and 0 errors**; **609 passed, 0 failed, 0 skipped**.
- Regression coverage includes a concave U-shaped component and checks that sampled points along every generated segment remain on or inside the selected indexed region.


### User-defined neighborhood pattern filter — 2026-12-26

- Added `CarpetPatternFilter`, an ordered indexed-neighborhood template engine with odd dimensions, explicit palette-index cells and wildcard cells.
- Rules read only from the original grid snapshot, so one replacement cannot trigger another rule later in the same pass.
- Full template windows are required by default; edge-partial matching is an explicit option.
- Added a Persian 3×3 template editor and replacement-color selector in the cleanup tab.
- Exact PR head `448adb0bcbe6d9d8e26305fffb90755e32d98ea3` passed PR workflow [#51849293835](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51849293835): Release build 0 warnings / 0 errors; **613/613 tests passed**.


### Pattern-filter scalability and final validation — 2026-12-26

- Pattern filtering now rejects a requested rule-set whose estimated map-cell comparisons exceed a fixed 100-million-work budget, before allocating the output map.
- Added a regression test for large-map work-budget enforcement.
- Exact PR head `e18d10793149dffc91c09bc90f697c35c380b053` passed PR workflow [#51849553810](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51849553810): Release solution build 0 warnings / 0 errors; **614 passed, 0 failed, 0 skipped**.


### Ordered global cleanup pipeline — 2026-12-26

- Added `CarpetGlobalCleanup` to compose small-component removal, neighborhood majority filtering and custom pattern rules in a fixed order.
- Each stage receives the previous stage's output; each individual operation still reads a stable snapshot and returns a copied map.
- The Persian cleanup tab now exposes checkboxes for selecting stages and a combined-run action, reusing the existing per-stage settings and template editor.
- Palette indices and stage parameters are validated before execution; the report lists changed knots and matches per stage.
- Exact PR head `6b9b5f81e12d79158cef57d41698bf0eefde8e50` passed PR workflow [#51850013097](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51850013097): Release build 0 warnings / 0 errors; **618 passed, 0 failed, 0 skipped**.
