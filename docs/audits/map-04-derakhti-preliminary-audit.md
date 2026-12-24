# Map 04 — Derakhti: preliminary reproducible audit

**Status:** preliminary pair audit only; not an accepted training sample and not evidence of model training.

## Input files

| Role | File | SHA-256 | Format/mode | Dimensions |
|---|---|---|---|---:|
| Original | `derkhti orginal.bmp` | `f1e076c0c072d36e4fc2b2bb975b7817a29b18035d27fbe0de321bafa41b0c3c` | BMP / P | 802 × 1132 |
| TechnoFarsh output | `9derakhti.bmp` | `9e9536d0aa48da3dee9b6b8e7ffc82906195de07ee002a9827392b27f4882c66` | BMP / RGB | 1181 × 1650 |

## Original palette

The original uses 12 palette indices. Counts are pixel counts in the original 802 × 1132 image.

| Index | RGB | Hex | Count |
|---:|---|---|---:|
| 0 | (246, 193, 66) | #F6C142 | 327422 |
| 1 | (241, 235, 219) | #F1EBDB | 176175 |
| 2 | (21, 115, 21) | #157315 | 91446 |
| 3 | (147, 20, 35) | #931423 | 85400 |
| 4 | (200, 67, 64) | #C84340 | 71135 |
| 5 | (147, 177, 201) | #93B1C9 | 54756 |
| 6 | (49, 61, 91) | #313D5B | 41166 |
| 7 | (109, 149, 23) | #6D9517 | 24841 |
| 8 | (254, 146, 146) | #FE9292 | 14581 |
| 9 | (184, 125, 64) | #B87D40 | 8842 |
| 10 | (103, 62, 20) | #673E14 | 7593 |
| 11 | (248, 192, 153) | #F8C099 | 4507 |

## Method and results

1. Read the original indexed BMP without changing its palette indices.
2. Read the output as RGB.
3. For each output pixel, compute squared Euclidean RGB distance to each of the 12 used original palette colors; assign the closest original palette index.
4. Resize the original index map to 1181 × 1650 using nearest-neighbor sampling and compare it with the mapped output index map.

| Metric | Result |
|---|---:|
| Output distinct RGB colors | 45 |
| Output pixels exactly equal to one of the original palette RGB values | 1,792,992 / 1,948,650 = 92.0120% |
| Output pixels not exactly equal to an original palette RGB value | 155,658 / 1,948,650 = 7.9880% |
| Maximum nearest-palette RGB Euclidean distance | 1.7321 |
| Mean nearest-palette RGB Euclidean distance | 0.09876 |
| Mapped output pixels using all 12 original indices | Yes |
| Nearest-neighbor resized-original vs mapped-output index agreement | 93.5905% |
| Raw RGB exact agreement against nearest-neighbor resized original RGB | 86.5538% |

Nearest-palette distance distribution: 0: 1,792,992 pixels; 1: 78,589; sqrt(2): 61,765; sqrt(3): 15,304.

## Interpretation and limitations

- The output has 45 RGB colors, but 92.0120% of its pixels are exactly one of the original 12 palette colors. The remaining pixels are at most sqrt(3) RGB units from a nearest original palette color.
- The 93.5905% index agreement is a simple same-canvas comparison after resizing the original with nearest-neighbor. It is not a geometric registration score and does not prove that the two maps are perfectly aligned.
- The 86.5538% raw RGB exact agreement is lower partly because the output contains slight RGB deviations even where its nearest original palette index agrees.
- No blur, smoothing, or continuous-color interpolation was applied in this audit.
- This one pair is not sufficient to validate generalization, approve a dataset, or claim that a model has learned real carpet patterns.

## Recommended next checks

1. Preserve both original files and their hashes as immutable raw inputs.
2. Produce a derived 12-index mapped output, recording the nearest-palette mapping and source hashes.
3. Inspect overlays and boundary disagreements; evaluate registration separately from palette agreement.
4. Keep this map's original and output within the same project split.
5. Do not treat this pair as an independent validation project or train a production model from it alone.


## Geometric registration follow-up (2026-12-24)

A checked-in feature-registration audit was run by GitHub Actions on commit `f7117f92eae1d31f7991b19b92990cebee26a0f5`. The run completed successfully: [Python Training Pipeline Tests — run 51642126108](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51642126108).

| Metric | Result |
|---|---:|
| Feature detector | SIFT |
| Ratio-test matches | 1,026 |
| RANSAC inliers | 647 |
| Inlier ratio | 63.0604% |
| Registered overlap of original canvas | 100.0000% |
| Palette-index agreement within overlap | 96.0331% (871,850 / 907,864 pixels) |

The transform is close to a uniform scale (approximately 0.679 × horizontally and 0.686 × vertically) with negligible translation/projective terms. The generated overlay was visually inspected and shows the main composition and border motifs aligned across the canvas. The difference image still contains scattered index disagreements, so this is not pixel-perfect identity.

The run's artifact `derakhti-map-04-registration-review` (artifact ID `17790878794`) contains the registration JSON, registered indexed BMP, overlay, overlap mask, and index-difference image. These results strengthen the preliminary alignment evidence, but feature matching on repetitive carpet motifs can still be ambiguous. A human reviewer must approve the pair before it is treated as ground-truth training data; it remains unapproved at this stage.
