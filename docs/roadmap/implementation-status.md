# Implementation status

## Implemented
- Windows WPF and .NET 8 solution.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import, palette selection and knot painting.
- Undo/redo, bounded four-connected flood fill, and nearest-neighbor resize.
- Desktop rectangular drag selection with a visible overlay and atomic fill-selection operation.
- Versioned project save/load.
- PNG/BMP export and color-usage analysis.
- Scrollable map view with mouse-wheel zoom.
- Windows print workflow, including Microsoft Print to PDF.

## Remaining before 1.0
- Selection copy/cut/move operations and selection-aware resize.
- Region-aware resize for medallion, corners, borders and motifs.
- Proportion-preserving and hybrid resize modes.
- Shape tools, palette editing and optimized large-map rendering.
- Trained AI model and inference implementation behind IMapReconstructionEngine.
- Dedicated PDF page layout, installer and end-to-end UI tests.

## Limitations
Nearest-neighbor resize is deterministic and color-exact, but it is not AI and does not understand carpet motifs. Rectangular selection is connected to the WPF editor; copy/cut/move and region-aware resize are still pending. IMapReconstructionEngine is an extension contract only; no trained model is included.
