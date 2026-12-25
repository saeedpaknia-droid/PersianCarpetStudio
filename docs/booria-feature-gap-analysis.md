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
| Palette edits and color usage reports | `CarpetPaletteEditor`, `CarpetAnalyzer`, indexed palette model | Present in core; harmony generation, color dictionaries and creel order were not found. |
| Resize, resample, quality comparison | `CarpetResizer`, `SmartCarpetResizer`, `CarpetResizeQualityAnalyzer`, resize preview windows | Present; no documented four-corner de-perspective implementation was found. |
| Semantic regions | `CarpetRegionDetector`, region editing and per-region resize policies | Present; not equivalent to a general-purpose raster selection/masking system. |
| Printing and production information | print preview/PDF, yarn consumption, inventory ledger, purchase planning, density and reports | Present in substantial part; Booria-specific TALAM/legacy report formats are not established. |
| 3D carpet preview | `Carpet3DPreviewWindow` and mini 3D preview | Present as relief preview; it is not the same as a material/room simulator. |
| RoboTuft raster-to-vector conversion | no vectorizer/path model found in Core/Application/Desktop source | Missing. High priority. |
| Polygon offset / centerline / skeleton tools | no corresponding path geometry engine found | Missing. High priority. |
| Path optimization and untufted travel-time estimate | no toolpath optimizer found | Missing. Booria's `PathOptimizer.dll` appears to use a Lin-Kernighan family optimizer; a basic nearest-neighbour/2-opt implementation is not claimed to be equivalent. |
| Pile / loop / double-pile color combiner | no corresponding model found | Missing. |
| Float inspection/repair | no directional run/float analyzer found | Missing. |
| Cross-planting frames and report | no frame/color plant report found | Missing. |
| Creel map / yarn-position mapping | yarn stock exists, but no ordered creel-slot mapping found | Missing as a distinct production feature. |
| Color harmony, color dictionary and saved schemes | no matching generator/dictionary engine found | Missing. |
| Point-paper removal, spot cleanup, neighborhood filters, thinning | no complete equivalent filter suite found | Missing/partial; current import/conversion is not equivalent to restoration filters. |
| Gradient, airbrush, curves, enhanced text and vector edit tools | pencil/fill/selection and transforms exist; no comparable complete tool suite found | Missing/partial. |
| Carpet-in-room / material simulation | no physical room/material renderer found | Missing. |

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
