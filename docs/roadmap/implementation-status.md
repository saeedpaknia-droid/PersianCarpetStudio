# Implementation status

## Implemented
- Windows WPF and .NET 8 solution.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import, palette selection and knot painting.
- Undo/redo, bounded four-connected flood fill, and nearest-neighbor resize.
- Validated rectangular knot-selection geometry in the Core model (desktop drag-selection UI is still pending).
- Versioned project save/load.
- PNG/BMP export and color-usage analysis.
- Scrollable map view with mouse-wheel zoom.
- Windows print workflow, including Microsoft Print to PDF.

## Remaining before 1.0
- Desktop rectangle-selection interaction and selection overlay.
- Region-aware resize for medallion, corners, borders and motifs.
- Proportion-preserving and hybrid resize modes.
- Shape tools, palette editing and optimized large-map rendering.
- Trained AI model and inference implementation behind IMapReconstructionEngine.
- Dedicated PDF page layout, installer and end-to-end UI tests.

## Limitations
Nearest-neighbor resize is deterministic and color-exact, but it is not AI and does not understand carpet motifs. The rectangular selection model currently validates and describes knot bounds; the WPF selection interaction is not yet connected. IMapReconstructionEngine is an extension contract only; no trained model is included.
