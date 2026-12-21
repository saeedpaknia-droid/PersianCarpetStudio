# Implementation status

## Implemented
- Windows WPF and .NET 8 solution.
- Exact RGBA palette and integer knot-grid model.
- BMP/PNG import, palette selection and knot painting.
- Undo/redo, bounded four-connected flood fill, and nearest-neighbor resize.
- Desktop rectangular drag selection with a visible overlay and atomic fill-selection operation.
- Core and desktop selection copy/cut/paste/move with exact palette indices and atomic undo/redo.
- Keyboard shortcuts: Ctrl+C/X/V, Ctrl+Z/Y; Alt+Arrow moves the selected rectangle by one knot.
- Core region metadata: named, typed, knot-aligned rectangles with bounds validation, overlap detection, and four resize policies.
- Versioned project save/load.
- PNG/BMP export and color-usage analysis.
- Scrollable map view with mouse-wheel zoom.
- Windows print workflow, including Microsoft Print to PDF.

## Remaining before 1.0
- Persist region metadata in project files and add region creation/editing tools to the desktop UI.
- Region-aware resize for medallion, corners, borders and motifs.
- Drag-to-move selection, configurable movement increments and shortcut customization.
- Proportion-preserving and hybrid resize modes.
- Shape tools, palette editing and optimized large-map rendering.
- Trained AI model and inference implementation behind IMapReconstructionEngine.
- Dedicated PDF page layout, installer and end-to-end UI tests.

## Limitations
Nearest-neighbor resize is deterministic and color-exact, but it is not AI and does not understand carpet motifs. Region metadata is currently a core model only: it is not yet persisted in project files or exposed in the desktop UI, and it does not itself perform resizing. Selection copy/cut/paste is available in the desktop editor using an in-app clipboard; the copied selection is cleared when another project is opened. IMapReconstructionEngine is an extension contract only; no trained model is included.
