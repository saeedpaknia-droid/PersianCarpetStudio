# Implementation status

## Implemented
- Windows WPF and .NET 8 solution.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import, palette selection and knot painting.
- Undo/redo, bounded four-connected flood fill, and nearest-neighbor resize.
- Desktop rectangular drag selection with a visible overlay and atomic fill-selection operation.
- Core selection copy, cut and paste with exact palette indices and atomic undo/redo.
- Versioned project save/load.
- PNG/BMP export and color-usage analysis.
- Scrollable map view with mouse-wheel zoom.
- Windows print workflow, including Microsoft Print to PDF.

## Remaining before 1.0
- Desktop clipboard controls for selection copy/cut/paste and selection-aware move.
- Region-aware resize for medallion, corners, borders and motifs.
- Proportion-preserving and hybrid resize modes.
- Shape tools, palette editing and optimized large-map rendering.
- Trained AI model and inference implementation behind IMapReconstructionEngine.
- Dedicated PDF page layout, installer and end-to-end UI tests.

## Limitations
Nearest-neighbor resize is deterministic and color-exact, but it is not AI and does not understand carpet motifs. Core selection copy/cut/paste is implemented; desktop clipboard controls and move interaction remain pending. IMapReconstructionEngine is an extension contract only; no trained model is included.
