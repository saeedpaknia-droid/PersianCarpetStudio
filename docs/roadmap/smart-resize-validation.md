# Smart resize validation

## Region geometry
The detector proposes four corner blocks, four border strips that stop before the corners, and a central medallion candidate. These rectangles are intentionally non-overlapping, so the complete proposal set can be activated together. The proposals remain heuristic and require visual review.

## Collision handling
The smart resizer checks source-region intersections and also checks destination rectangles after mapping. This second check catches separate tiny regions that collapse onto the same output knot at low target resolutions. Shared rounded boundaries prevent ordinary adjacent regions from acquiring artificial overlaps.

## Preview and commit
Smart resize is preview-first in the desktop app. The original and candidate maps are shown side by side using nearest-neighbor sampling. The user must choose Apply resize; Cancel leaves the active document and edit history unchanged.

## Pixel fidelity
All resize operations write palette indices only. The preview may downsample very large maps for display, but it does not modify the candidate document. No smoothing, interpolation, or palette blending is performed.
