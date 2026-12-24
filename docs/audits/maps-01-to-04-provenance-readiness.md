# Provenance readiness review — maps 1–4

**Status: metadata-only review. All ten derivative pairs remain unresolved; none is approved for training.**

**Review date:** 2026-12-23  
**Working branch:** `work/carpet-training-dataset-pipeline`  
**Evidence source:** the committed dimension-scale registration report and the dimensions recorded in the project handoff. The source bitmap files and generated image outputs were not present in the current review workspace, so this report does not claim a new visual inspection or a new image-processing run.

## Why this review is needed

The dimension-scale transform maps the derivative canvas to the original canvas using separate horizontal and vertical scale factors. That is valid only when the complete derivative canvas corresponds to the complete original canvas under the same axis-aligned resize operation.

The transform can accommodate **anisotropic resizing** (different scale in X and Y). Therefore a difference in aspect ratio does not automatically invalidate it. However, a large difference means the full-canvas-resize assumption must be explicitly confirmed; it must not be inferred from image dimensions or a high index-agreement score.

For each pair below:

- Original aspect ratio = original width / original height.
- Derivative aspect ratio = derivative width / derivative height.
- Aspect-ratio change = (derivative aspect ratio / original aspect ratio − 1) × 100%.
- `scaleX` = original width / derivative width.
- `scaleY` = original height / derivative height.
- Anisotropy = (`scaleX` / `scaleY` − 1) × 100%. A non-zero value means the dimension-scale candidate stretches one axis relative to the other.

## Per-pair metadata and registration evidence

| Project | Derivative | Original → derivative dimensions | Aspect-ratio change | X/Y scale ratio change | Dimension-scale index agreement | Decision |
|---|---:|---:|---:|---:|---:|---|
| Golestani | 600×900 | 2000×2800 → 600×900 | −6.67% | +7.14% | 49.36% | Unresolved |
| Golestani | 1000×1500 | 2000×2800 → 1000×1500 | −6.67% | +7.14% | 70.77% | Unresolved |
| Golestani | 1217×1610 | 2000×2800 → 1217×1610 | +5.83% | −5.51% | 75.49% | Unresolved |
| Golestani | 1610×2396 | 2000×2800 → 1610×2396 | −5.93% | +6.30% | 88.08% | Unresolved |
| Golestani | 2000×2000 | 2000×2800 → 2000×2000 | +40.00% | −28.57% | 89.46% | **High-priority provenance check** |
| Golestani | 2400×3200 | 2000×2800 → 2400×3200 | +5.00% | −4.76% | 94.88% | Unresolved |
| FourBag | 945×1417 | 802×1132 → 945×1417 | −5.87% | +6.23% | 99.34% | Unresolved |
| Anahita | 922×1302 | 1089×1623 → 922×1302 | +5.54% | −5.25% | 88.46% | Unresolved |
| Anahita | 1628×2171 | 1089×1623 → 1628×2171 | +11.76% | −10.52% | 94.38% | **High-priority provenance check** |
| Derakhti | 1181×1650 | 802×1132 → 1181×1650 | +1.03% | −1.02% | 96.94% | Unresolved |

## Interpretation

1. **The 2000×2000 Golestani derivative needs the strongest provenance check.** Its aspect ratio is 40% higher than the original. The dimension-scale candidate uses a 1.00× horizontal scale and a 1.40× vertical scale in output-to-original coordinates. This is a substantial axis difference. Confirm whether the entire original canvas was intentionally stretched to a square. If it was cropped, padded, or framed into a square, the current dimension-scale transform is not valid.
2. **The 1628×2171 Anahita derivative is the next highest-priority check.** Its aspect ratio differs by 11.76%, requiring about 10.52% relative difference between the X and Y scale factors.
3. **The remaining pairs also require provenance confirmation.** Most have roughly 4.8%–7.1% X/Y scale-factor differences. Derakhti is closest to proportional scaling at about 1.02%.
4. A 100% canvas-overlap result from the dimension-scale transform is not independent proof of correct coverage: the transform is constructed from the two canvas dimensions and maps the output canvas into the original canvas by design.
5. High index agreement is useful supporting evidence, not proof of provenance, correct repeated-motif correspondence, or palette semantics. Conversely, low agreement on a heavily downscaled derivative is not by itself proof of a bad transform because downsampling destroys source detail.

## Pair decisions

- **Accepted:** 0
- **Rejected:** 0
- **Unresolved:** 10

No pair can be accepted on metadata alone. No pair is rejected solely because its aspect ratio differs; anisotropic full-canvas resizing is possible, but it must be confirmed and visually checked.

## Evidence required to close this gate

For every derivative, record one of these source-history outcomes:

- `full_canvas_resize_uniform`: the full original canvas was resized with the same X/Y scale (aspect ratio preserved, aside from rounding).
- `full_canvas_resize_anisotropic`: the full original canvas was resized independently in X and Y; record that this distortion was intentional.
- `crop_or_padding`: any crop, border insertion, canvas extension, framing, or content removal occurred. Do not approve the current dimension-scale transform; estimate and inspect a crop-aware transform instead.
- `rotation_or_local_edit`: rotation, perspective change, local retouching, or non-uniform local deformation occurred. A simple dimension-scale transform is not valid.
- `unknown`: keep the pair unresolved.

Then inspect the full-resolution original, registered indexed BMP, overlay, overlap mask, and difference image. Check all four borders and corners, central medallions, repeated motifs, and palette-index meaning. Use nearest-neighbor only for discrete index rasters; do not blur, smooth, or interpolate palette indices.

## Current workspace limitation

The prior handoff records that all ten dimension-scale CLI runs and their diagnostic outputs completed in an earlier session. Those input and output image files are not present in the current workspace, so the visual review has not been repeated here. This report is a reproducible metadata/provenance triage derived from the committed dimensions and reported metrics, not a replacement for full-resolution inspection.

## Next action

Re-open the original `Gali.zip` and the prior result bundle, or regenerate the outputs from the original archive. Confirm the source history for each derivative, starting with Golestani 2000×2000 and Anahita 1628×2171. Keep all ten pairs out of the final training dataset until these checks are complete.
