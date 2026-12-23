# Dimension-scale registration review — maps 1–4

**Status: second candidate registration method; visual review still required. No derivative pair is approved for training.**

## Scope

The uploaded `Gali.zip` contains four indexed BMP originals and ten RGB BMP derivatives:

- Golestani original: 2000×2800; derivatives 600×900, 1000×1500, 1217×1610, 1610×2396, 2000×2000, and 2400×3200.
- FourBag original: 802×1132; derivative 945×1417.
- Anahita original: 1089×1623; derivatives 922×1302 and 1628×2171.
- Derakhti original: 802×1132; derivative 1181×1650.

## Why a second transform was tested

The first committed-script batch used SIFT feature matches to estimate an output-to-original homography (maximum grayscale feature dimension 512 px, 12,000 SIFT feature cap, Lowe ratio 0.75, RANSAC threshold 4 px). Although overlap was near 100%, the index-agreement results were unexpectedly low for some pairs.

Inspection of the transforms showed small scale deviations from the exact ratios implied by the original and derivative canvas dimensions. For a dense, high-frequency carpet image, even a small scale drift can produce many per-pixel index disagreements.

A second candidate was therefore evaluated using a dimension-derived, center-aligned axis scale. This is a different transform hypothesis; it does not overwrite the earlier feature-homography results.

## Dimension-scale transform

Let the original canvas be W×H and the derivative canvas be w×h. Define sx=W/w and sy=H/h. The output-to-original coordinate mapping is:

```text
x' = sx * x + (sx - 1) / 2
y' = sy * y + (sy - 1) / 2
```

This is the center-aligned pixel-coordinate convention used by common image-resize operations. The transform contains no rotation, shear, perspective, or translation beyond the half-pixel center offset.

**Critical assumption:** the derivative must be a resize of the *entire* original canvas, without crop, padding, rotation, or local deformation. File dimensions and the visual overlays are consistent with this assumption, but the image files alone do not prove how the derivatives were created. Do not use this mode for cropped/padded images.

RGB derivative pixels were mapped to the nearest used RGB color in the original palette using squared Euclidean RGB distance. Index rasters were warped with nearest-neighbor only. No blur, smoothing, or interpolation of discrete palette indices was used.

## Results comparison

| Pair | SIFT matches | SIFT inliers | SIFT inlier % | Feature-homography agreement | Dimension-scale agreement | Change |
|---|---:|---:|---:|---:|---:|---:|
| FourBag 945×1417 | 695 | 485 | 69.8 | 88.80% | 99.34% | +10.54 pp |
| Anahita 922×1302 | 574 | 184 | 32.1 | 86.71% | 88.46% | +1.75 pp |
| Derakhti 1181×1650 | 1145 | 738 | 64.5 | 78.67% | 96.94% | +18.27 pp |
| Anahita 1628×2171 | 506 | 120 | 23.7 | 75.65% | 94.38% | +18.73 pp |
| Golestani 2400×3200 | 2084 | 1954 | 93.8 | 74.77% | 94.88% | +20.11 pp |
| Golestani 1610×2396 | 1854 | 1757 | 94.8 | 69.21% | 88.08% | +18.87 pp |
| Golestani 1217×1610 | 1348 | 1190 | 88.3 | 67.73% | 75.49% | +7.76 pp |
| Golestani 2000×2000 | 1111 | 894 | 80.5 | 66.20% | 89.46% | +23.26 pp |
| Golestani 1000×1500 | 1067 | 899 | 84.3 | 54.12% | 70.77% | +16.65 pp |
| Golestani 600×900 | 278 | 180 | 64.7 | 40.23% | 49.36% | +9.13 pp |

All ten dimension-scale candidates have 100% canvas overlap under the dimension transform. Agreement is measured after mapping derivative RGB pixels to the nearest original palette color and warping the resulting discrete indices.

The fraction of derivative pixels that exactly equal a used original-palette RGB value was:
- Golestani derivatives: 100.00% each.
- FourBag: 95.10%.
- Anahita 922×1302: 88.76%.
- Anahita 1628×2171: 91.34%.
- Derakhti: 92.01%.

For the non-Golestani derivatives, remaining RGB pixels are still mapped to the nearest used original palette color; the corresponding reports record the mean nearest-palette RGB distance.

## Spatial consistency check

Each dimension-scale registered map was compared with its original in a 3×3 grid. The table shows the minimum and maximum exact-index agreement among the nine cells, their spread, and agreement in the outer 5% border band versus the central 90% rectangle.

| Pair | Lowest 3×3 cell | Highest 3×3 cell | Spread | Outer 5% band | Central 90% |
|---|---:|---:|---:|---:|---:|
| FourBag 945×1417 | 99.2% | 99.5% | 0.3 pp | 99.6% | 99.3% |
| Anahita 922×1302 | 87.9% | 89.9% | 2.0 pp | 89.6% | 88.2% |
| Derakhti 1181×1650 | 96.6% | 97.5% | 0.9 pp | 95.7% | 97.2% |
| Anahita 1628×2171 | 92.9% | 96.6% | 3.7 pp | 91.5% | 94.9% |
| Golestani 2400×3200 | 94.2% | 95.7% | 1.5 pp | 95.5% | 94.8% |
| Golestani 1610×2396 | 87.5% | 88.9% | 1.4 pp | 89.8% | 87.7% |
| Golestani 1217×1610 | 74.4% | 77.4% | 3.0 pp | 79.2% | 74.8% |
| Golestani 2000×2000 | 88.7% | 90.2% | 1.5 pp | 91.1% | 89.1% |
| Golestani 1000×1500 | 69.7% | 73.3% | 3.6 pp | 75.1% | 69.9% |
| Golestani 600×900 | 47.4% | 52.5% | 5.1 pp | 56.4% | 48.0% |

The small cell-to-cell spreads provide additional evidence that the dimension-scale candidate is not failing in only one localized region. This is a coarse spatial check, not proof against subtle local distortion, small shifts, edits, or wrong repeated-motif correspondence. The outer-border and center figures are descriptive and should not be used as automatic acceptance thresholds.

The full regional values are included in `regional_agreement.csv` and per-pair `*_regional_review.json` files in the result bundle.

## Interpretation

- The dimension-scale candidate has higher exact index agreement than the feature-homography result for all ten pairs. The largest gains are Golestani 2000×2000 (+23.26 percentage points), Golestani 2400×3200 (+20.11), Anahita 1628×2171 (+18.73), and Derakhti (+18.27).
- This supports the possibility that feature matching drifted slightly on repetitive motifs. It does not prove that dimension scaling is valid for every derivative; the full-canvas-resize assumption must be checked.
- The lower agreement for Golestani 600×900 (49.36%) and 1000×1500 (70.77%) is consistent with information loss from downsampling. It is not, by itself, proof of geometric misalignment or damaged source content.
- Anahita has relatively weak SIFT support (120 and 184 inliers), so the SIFT-derived transforms deserve particular caution even where their agreement score is moderately high.
- High pixel agreement is not proof of correct motif identity or palette provenance. Review the full-resolution original, overlay, overlap mask, and red/green difference view at borders, corners, central motifs, and repeated pattern regions.
- No pair is certified as training-ready by this audit.

## Repository implementation and CI

The opt-in CLI mode was added to `training/register_bitmap_pair.py`:

```bash
python training/register_bitmap_pair.py --original "original.bmp" --output "resized.bmp" --report "registration.json" --warped-output "registered-indexed.bmp" --overlay-output "overlay.png" --overlap-mask-output "overlap-mask.png" --difference-output "index-difference.png" --transform-mode dimension-scale
```

The default remains `feature-homography`. The new mode is only for verified full-canvas resizes. A unit test checks the center-aligned transform and rejects non-positive dimensions.

- Implementation commit: `420b6bcd49f2351827cfa5600b401476d194f9cd`.
- Transform test commit: `3f6f32798d5395585d81da0b8940399e5c1a0f0d`.
- Documentation commit: `91c4c4030975d3602d733df53806f8f5e81f3b10`.
- GitHub Actions run `51181607286` for commit `91c4c403` completed successfully; the `training-tests` job passed.

The committed `dimension-scale` CLI mode was executed on all ten real image pairs. The local script copy used for execution matched Git blob SHA `a6547fd93b60174091e0f6601d5b0456ccabfead` exactly; all ten commands completed successfully. Registered BMP, overlay, overlap-mask, and difference-image pixel arrays, as well as index-agreement counts and percentages, were compared with the earlier independent candidate batch and were identical for all ten pairs. Raw CLI JSON reports and a run manifest are included in the separate results archive.

## Required next steps

1. Confirm the full-canvas-resize assumption for each source/derivative pair; record whether any derivative was cropped, padded, rotated, or otherwise edited.
2. Manually inspect the dimension-scale overlays and difference images at full resolution. Mark each pair accepted, rejected, or unresolved; do not infer acceptance from the score alone.
3. For accepted pairs, verify that source and target palette semantics match the intended learning task and preserve the original palette-index meaning.
4. Keep every derivative of one carpet design in the same project-level data split to prevent leakage.
5. Only after enough diverse, verified pairs exist should the final dataset be built and training considered.

The final training dataset has not been built and no model has been trained.
