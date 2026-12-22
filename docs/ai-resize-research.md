# AI-assisted carpet resize research

## Purpose

Build a carpet-aware resize workflow for indexed/palette-based Persian rug maps. The target is not ordinary photo resizing: knot colors and structural motifs must remain readable and usable as a weaving chart.

## Reference observations

The supplied reference set was reported as:

| Sample | Dimensions |
|---|---:|
| Original | 2000 × 2800 |
| Enlarged | 2400 × 3200 |
| Square conversion | 2000 × 2000 |
| Reduced | 1610 × 2396 |
| Reduced | 1217 × 1610 |
| Reduced | 1000 × 1500 |

The original and five outputs were reported to use the same 43 palette colors. This is a useful observation, but it does not by itself prove the internal algorithm or that all pixel indices are unchanged.

A prior nearest-neighbor comparison reported exact-pixel agreement of 93.63%, 93.86%, 92.46%, 83.80%, and 71.06% for the five outputs respectively. These figures are reference measurements from the supplied comparison and should be reproduced by a repeatable test harness before being treated as release-grade benchmarks.

## Engineering requirements

1. Preserve palette entries and knot indices whenever the operation does not explicitly request palette reduction.
2. Never blend colors or introduce interpolated colors in weaving-map mode.
3. Support independent width and height targets.
4. Preserve semantic regions and allow each region to select a resize policy.
5. Provide a preview with before/after dimensions, palette count, and warnings for region overlap or excessive motif distortion.
6. Keep the existing deterministic methods available as baselines.
7. Do not label heuristic processing as AI. A trained model must be separately versioned, evaluated, and optionally disabled.

## Planned pipeline

1. Validate source map, palette, and target dimensions.
2. Detect or load semantic regions: outer border, inner border, corners, medallion, field, and motifs.
3. Resolve overlapping regions with an explicit priority rule and show conflicts to the user.
4. Resize each region according to its selected policy: preserve aspect, fit bounds, repeat pattern, or independent.
5. Reassemble regions while maintaining exact palette indices.
6. Run validation: palette preservation, dimensions, region bounds, symmetry diagnostics, and connected-component changes.
7. Present a side-by-side preview and allow the user to accept or undo.

## AI model boundary

The current application contains deterministic nearest-neighbor and heuristic region-detection/resizing. Neither is a trained AI model. The future model should learn structural correspondence between source and target rug layouts, but must emit palette-indexed knot maps or a constrained representation that can be converted back to exact palette indices. Model output must be validated before it can replace the source document.

## Next implementation tasks

- Add a repeatable image-comparison harness for the supplied reference set.
- Add region-overlap detection and deterministic conflict resolution.
- Add resize quality metrics for motif distortion and border continuity.
- Add a preview report comparing baseline and region-aware outputs.
- Only then evaluate a trained model against the deterministic baselines.
