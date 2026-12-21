# Implementation status

## Implemented
- Windows WPF and .NET 8 solution.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import, palette selection and knot painting.
- Undo/redo, nearest-neighbor resize, project save/load.
- PNG/BMP export and color-usage analysis.
- Scrollable map view with mouse-wheel zoom.

## Remaining before 1.0
- Region-aware resize for medallion, corners, borders and motifs.
- Proportion-preserving and hybrid resize modes.
- Selection, flood fill, shape tools, palette editing and optimized large-map rendering.
- Trained AI model and inference implementation behind IMapReconstructionEngine.
- PDF/print layout, installer and end-to-end UI tests.

## Limitations
Nearest-neighbor resize is deterministic and color-exact, but it is not AI and does not understand carpet motifs. IMapReconstructionEngine is an extension contract only; no trained model is included.
