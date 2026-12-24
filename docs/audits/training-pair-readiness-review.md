# Training-pair readiness review

**Branch:** `work/carpet-training-dataset-pipeline`  
**Review date:** 2026-12-23  
**Status:** raw assets verified; supervised training samples not yet collected or approved.

## Verified repository state

- The raw-asset manifest lists 21 BMP payloads stored in the repository: 6 indexed originals (P mode) and 15 RGB derivatives.
- The raw-asset import workflow completed successfully and reported remote SHA-256 readback checks for all 21 image files.
- The Python training preparation tests passed in GitHub Actions run [51301199586](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51301199586).
- The Windows build and test workflow passed in GitHub Actions run [51301199691](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51301199691).
- The Windows build and test workflow passed on the current reviewed revision in run [51324603653](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51324603653), and passed again on the latest documentation revision in run [51325535876](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51325535876).
- The Python workflow generated the 10-record visual-review and synthetic-candidate artifacts in run [51324603672](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51324603672), then completed successfully again on the latest documentation revision in run [51325535891](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51325535891). The five user-excluded raw BMPs remain preserved unchanged and absent from downstream outputs.
- A recursive repository-tree review at this branch head found no exported training-pair JSON files and no populated `training/samples/` directory.
- Therefore, no final dataset index, train/validation split, or trained model is claimed by this review.

## Existing pair-export contract

The desktop application contains a training-pair exporter and command. It exports a source map and a separately selected target map to JSON. The exporter rejects a pair unless both maps have exactly the same ordered RGBA palette. It serializes integer palette indices, dimensions, density, and region metadata.

The Python preparation tool validates this schema and groups samples by `projectName` when assigning train/validation splits. This prevents samples with the same project name from crossing the split boundary, but it does not determine whether a source/target pair is visually or semantically correct.

## Visual-review artifact: preliminary triage only

The artifact's four-panel sheets show the indexed original, the RGB derivative mapped to the nearest original-palette color and dimension-registered with nearest-neighbor sampling, an overlay, and an index-agreement diagnostic (green = mapped index match; red = mapped index difference).

The remaining 10 records report 100% canvas overlap because the selected transform scales the entire derivative canvas to the original dimensions. This is a property of the dimension-scale transform, **not independent proof of correct geometric registration**. The agreement percentage compares original indices with reconstructed nearest-palette indices; it is not an exact comparison against the derivative's original labels, because those labels are not present in the RGB files.

| Design / derivative | Reconstructed index agreement | Visual triage |
|---|---:|---|
| Golestani / 2400x3200 | 95.67% | Strong broad correspondence and high diagnostic agreement; high-priority review. |
| Golestani / 1610x2396 | 88.08% | Broad correspondence visible; retain for review. |
| FourBag / 4bag945 | 99.34% | Very strong visual correspondence; high-priority review. |
| Anahita / 12anahita | 94.42% | Strong broad correspondence; high-priority review. |
| Anahita / 4anahita | 88.45% | Broad correspondence visible; retain for review. |
| Derakhti / 9derakhti | 96.94% | Strong broad correspondence; high-priority review. |
| Hamedan / 6hamedan | 91.85% | Broad correspondence with localized disagreement; retain for review. |
| Hamedan / 12hamedan | 98.34% | Very strong broad correspondence; high-priority review. |
| Heris / 6heris | 89.59% | Broad correspondence with visible localized differences; retain for review. |
| Heris / 12heris | 97.08% | Strong broad correspondence; high-priority review. |

An additional visual spot-check of all 10 generated review sheets found broad whole-design correspondence in each displayed original/registered comparison. No obvious crop, rotation, or major canvas displacement stood out at sheet scale. This is only a coarse visual observation: the sheets are downscaled, and subtle local motif or color-index errors require full-resolution inspection.

These are **AI-assisted visual triage labels, not pair decisions**. No pair has been approved or rejected. A high score cannot establish the exact palette-index labels, and visual similarity cannot establish that the derivative is a valid target for the intended reconstruction task. The next human review should inspect full-resolution originals and derivatives, border continuity, motif geometry, aspect-ratio changes, and any resampling artifacts.

## Important limits for the 21 raw BMP files

- The indexed originals and RGB derivatives are useful raw evidence, but an RGB derivative does not contain the original palette-index IDs.
- Nearest-palette reconstruction can create candidate index labels; it cannot prove the original knot indices or establish an approved training target.
- The preliminary geometric and palette audits are not final pair approvals.
- Do not automatically turn the remaining derivatives into supervised targets. Each candidate requires visual registration review and explicit pair approval.
- Any resizing or warping of discrete palette-index maps must use nearest-neighbor only. Do not blur, smooth, or use ordinary interpolation.

## Next safe step

Have a reviewer make an explicit decision for each candidate after inspecting the full-resolution raw files. Record only those actual human decisions with `training/record_pair_decision.py`, which binds each decision to the exact raw image SHA-256 values. Only approved pairs should be exported through the lossless application exporter and passed to `training/prepare_dataset.py`.

**Conclusion:** the storage, diagnostic gallery, and validation infrastructure are in place. The visual artifact supports prioritizing candidates for closer review, but it does not constitute a verified supervised training dataset and does not authorize model training.

## User-directed exclusion

At the user's direction, five derivatives are excluded from all downstream processing, candidate generation, visual review, and quality metrics: Golestani 2000x2000 (`data/raw/Golestani/TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp`), Golestani 600x900 (`data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp`), Golestani 1000x1500 (`data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp`), Golestani 1217x1610 (`data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp`), and Hamedan 3 (`data/raw/Hamedan/3hamedan.bmp`). Their raw BMP files and manifest records are retained unchanged for provenance; they are no longer active candidates.


## Latest post-exclusion diagnostic run

The latest successful Python workflow run (GitHub Actions run 51325535891) regenerated
10 visual-review records, 10 synthetic index-preserving candidates, and 10 quality
metric records. The five user-excluded derivatives are absent from all three outputs.
The generated files are available as the `carpet-pair-visual-review` and
`synthetic-index-preserving-candidates` workflow artifacts.

The maximum per-palette-index area-share drift and directional transition-rate
changes for the remaining synthetic candidates are:

| Design / candidate dimensions | Max area-share drift (pp) | Horizontal transition change (pp) | Vertical transition change (pp) |
|---|---:|---:|---:|
| Golestani / 2400x3200 | 0.0267 | -5.54 | -4.29 |
| Golestani / 1610x2396 | 0.0845 | +3.93 | +2.69 |
| FourBag / 945x1417 | 0.3004 | -1.80 | -2.36 |
| Anahita / 1628x2171 | 0.0954 | -10.52 | -7.55 |
| Anahita / 922x1302 | 0.4160 | +2.45 | +2.92 |
| Derakhti / 1181x1650 | 0.1148 | -7.30 | -6.45 |
| Hamedan / 1000x1500 | 0.0961 | +1.95 | +1.51 |
| Hamedan / 1500x2000 | 0.1000 | -4.97 | -3.00 |
| Heris / 800x1200 | 0.2192 | +2.88 | +1.63 |
| Heris / 1200x1600 | 0.1439 | -4.35 | -3.17 |

Area-share drift is the maximum absolute difference in the percentage share of any
palette index. Transition changes are candidate-minus-original differences in
adjacent-pixel transition rates, expressed in percentage points. These are
diagnostics of the synthetic nearest-neighbor resize, not measures of whether an
RGB derivative is a valid target. In particular, a small area-share drift does not
prove motif alignment, and a transition-rate change is not by itself a rejection
criterion. All 10 records remain unapproved pending human review.
