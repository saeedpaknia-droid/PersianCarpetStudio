# Implementation status

## Implemented
- Windows WPF desktop app targeting .NET 8.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import with exact decoded RGBA color retention.
- Deterministic median-cut conversion into a user-limited weaving palette (1–256 colors).
- Palette editing: replace selected color, add color, and remove unused colors with index/profile remapping.
- Knot pencil, flood fill, rectangular selection, selection copy/cut/paste, move, mirror, rotate, and keyboard shortcuts.
- Undo/redo for supported knot edit operations.
- Semantic regions: medallion, corner, border, motif, and custom rectangles with validation and project persistence.
- Four-corner and four-side border layouts, inner frames, duplicate, center, mirror, and coordinate editing.
- Heuristic region suggestions using knot-by-knot corner comparison under horizontal/vertical reflections, opposite-edge color-distribution similarity, and central symmetry. These are geometry proposals, not a trained AI model.
- Multi-row border pattern tiling with configurable motif gap, row gap, selected sides, overlap validation, and atomic undo/redo.
- Nearest-neighbor resize and region-aware resize policies: PreserveAspect, FitToBounds, RepeatPattern, Independent, and RepeatAlongLongAxis for border strips; policy can be edited per region in the desktop UI.
- Smart resize preview-first workflow with side-by-side original/result, explicit Apply or Cancel, and display-only downsampling for large maps.
- Non-overlapping heuristic proposals for central medallion, corner blocks, and border strips; source and mapped-target region collision checks prevent silent overwrite, including tiny regions collapsing onto the same target knot.
- Optional physical-size preservation by adjusting horizontal/vertical knot density.
- Yarn material profiles, calibration, inventory, waste, purchase amount, and cost estimation.
- Printable yarn/cost report and CSV export for Excel.
- Project save/load, PNG/BMP export, selection/region export, and print/PDF workflow.
- Map analysis, palette usage, symmetry analysis, zoom/pan, and a lightweight WPF 3D relief preview with interactive orbit, tilt, zoom, and reset controls.
- GitHub Actions for Windows CI and a self-contained win-x64 ZIP package.

## Remaining before 1.0
- A genuinely trained AI model for motif/region recognition and image reconstruction; current suggestions are heuristic only.
- Broader visual regression fixtures from real carpet maps, plus Windows UI automation to verify the preview and Apply/Cancel workflow end to end.
- Texture/material realism and performance profiling on large maps; basic interactive orbit, tilt, and zoom controls are implemented.
- Multi-page print preview with poster-style tiled carpet pages and direct print / Microsoft Print to PDF handoff.
- UI automation and end-to-end testing on Windows 10 and Windows 11.
- Code signing, branded application icon, version tagging, and formal release process.
- Accessibility, localization, and final usability review.

## Important limitations
- Nearest-neighbor resizing and median-cut palette reduction are deterministic algorithms, not AI.
- Palette reduction may merge distinct source colors; per-color yarn profiles are reset when this happens and should be recalibrated.
- Heuristic region suggestions require visual review and can be wrong on asymmetric or unusually designed carpets.
- The 3D view is a relief preview sampled at up to approximately 160 cells along the longest side; it is not a physically accurate pile simulation.
- Yarn mass and cost are estimates based on user-supplied calibration, stock, and prices.
- The Windows workflow builds an Inno Setup installer EXE and a self-contained portable ZIP. The installer is not code-signed yet.
