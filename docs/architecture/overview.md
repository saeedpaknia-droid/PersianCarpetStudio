# Architecture overview

## Dependency direction

- **Core** owns the knot grid, palette, region, density, and deterministic domain rules. It must not depend on WPF, file formats, or AI libraries.
- **Application** coordinates use cases and defines ports for persistence, import/export, and image analysis.
- **Infrastructure** implements persistence and image adapters.
- **Desktop** is the WPF presentation layer.
- **AI** will be an optional adapter around ONNX Runtime. Core editing must remain usable without AI.

## Data integrity

The canonical editable representation is an integer color-index grid. Each cell represents one knot. No smoothing, anti-aliasing, or implicit color interpolation is allowed in core operations. Rendering may scale the view for display, but must not mutate source knot data.

## Density

Horizontal and vertical density are independent values, expressed as knots per 7 cm. Physical dimensions and grid dimensions are separate concepts and must be converted explicitly.

## Region-aware resizing

Future resize planning will classify regions such as medallion, corner pieces, border, and independent motifs. Each region receives a named policy; the default hybrid planner must preserve the identity of motifs and avoid silently distorting protected regions.
