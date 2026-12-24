# Geometric registration audit — maps 1–4

**Status: preliminary computational audit only. None of the ten derivative pairs is approved for training.**

## Scope

The supplied `Gali.zip` contained 14 BMP files: four indexed originals and ten RGB derivatives:
- Golestani: six derivatives (1000×1500, 1217×1610, 1610×2396, 600×900, 2400×3200, 2000×2000).
- FourBag: one derivative (945×1417).
- Anahita: two derivatives (1628×2171, 922×1302).
- Derakhti: one derivative (1181×1650).

## Method and correction

- Original images were indexed BMP (P mode); original palette indices were retained.
- RGB derivative pixels were mapped to the nearest used RGB color in the original palette using squared Euclidean RGB distance. Arithmetic was explicitly promoted to int32 to avoid signed int16 overflow in squared differences.
- SIFT features were extracted from grayscale images after downscaling. The first four Golestani derivatives used a 1200 px maximum dimension; the remaining six pairs used 1000 px. Keypoint coordinates were mapped back to native image coordinates.
- Output-to-original homography was estimated using BFMatcher, Lowe ratio 0.75, and RANSAC reprojection threshold 4 px.
- Registered index rasters were warped using nearest-neighbor only. No blur, smoothing, or palette-index interpolation was used.
- Each pair has a JSON report, registered indexed BMP, overlay, overlap mask, and index-difference image in the generated result bundle.

**Repository note:** these results came from a separate experimental implementation, not from executing the checked-in `training/register_bitmap_pair.py`. The checked-in script now includes int32 palette-distance arithmetic and bounded grayscale feature extraction, but it has not yet been run against all ten supplied pairs. The experimental results above must not be attributed to the checked-in script. No pair is approved for training.

## Results

| Project | Derivative | Matches | Inliers | Inlier % | Original overlap % | Index agreement % |
|---|---:|---:|---:|---:|---:|---:|
| Anahita | 1628×2171 | 133 | 42 | 31.6 | 100.0 | 92.3 |
| Anahita | 922×1302 | 120 | 49 | 40.8 | 100.0 | 87.2 |
| Derakhti | 1181×1650 | 666 | 413 | 62.0 | 99.9 | 91.4 |
| FourBag | 945×1417 | 214 | 132 | 61.7 | 99.9 | 97.1 |
| Golestani | 1000×1500 | 846 | 811 | 95.9 | 99.9 | 62.2 |
| Golestani | 1217×1610 | 1124 | 1073 | 95.5 | 99.9 | 68.8 |
| Golestani | 1610×2396 | 1870 | 1758 | 94.0 | 100.0 | 85.9 |
| Golestani | 600×900 | 94 | 85 | 90.4 | 99.9 | 46.1 |
| Golestani | 2000×2000 | 675 | 636 | 94.2 | 99.9 | 71.3 |
| Golestani | 2400×3200 | 1772 | 1643 | 92.7 | 100.0 | 87.1 |

## Interpretation and limitations

- High overlap and high inlier ratio do not prove that repeated motifs have been matched correctly.
- Anahita has relatively low inlier ratios; those registrations are especially provisional despite high pixel agreement.
- Golestani index agreement varies substantially by derivative. This may reflect resampling/color quantization and alignment differences; it is not, by itself, proof of source damage.
- Palette mapping is lossy when an RGB derivative contains colors not exactly present in the original palette. Agreement is measured after nearest-palette mapping, not by recovering original source index labels.
- Overlays and difference maps are screening aids. Full-resolution visual inspection is still required, especially at borders, corners, central medallions, and repeated motifs.
- Homography plausibility and local motif correspondence have not been independently approved.
- No final dataset has been assembled and no model has been trained.

## Required next steps

1. Inspect all ten overlays and difference maps at full resolution.
2. Validate projected corners, orientation, scale, and local motif correspondence; reject transforms that only have a high inlier ratio.
3. Run and test the checked-in registration script on the supplied pairs; its int32 palette-distance arithmetic is already present, but full-pair execution remains unverified.
4. Distinguish palette quantization effects from geometric/resampling differences before accepting low-agreement pairs.
5. Record an explicit accepted/rejected decision for each pair. Keep every derivative of one design in the same project-level dataset split.
