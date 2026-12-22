# Carpet data model

## Canonical representation

A carpet document contains:

- **KnotGrid:** width × height integer cells; each cell is a zero-based palette index.
- **CarpetPalette:** ordered RGBA entries. Palette order is significant because grid cells refer to palette indices.
- **CarpetDensity:** independent horizontal and vertical density values, currently expressed as knots per 7 cm.
- **Name:** a non-empty project label.

## Integrity rules

- Grid dimensions must be positive.
- Color indices must be non-negative and must resolve inside the document palette.
- Palette must contain at least one entry.
- RGBA values are stored as exact 8-bit channels; no color interpolation is performed by the core model.
- Array-returning APIs provide copies so callers cannot mutate internal storage accidentally.

Image import must explicitly map source pixel values into this representation and report any conversion or palette expansion. It must not silently blur, smooth, or resample the source.
