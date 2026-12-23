# Training-pair readiness review

**Branch:** `work/carpet-training-dataset-pipeline`  
**Review date:** 2026-12-23  
**Status:** raw assets verified; supervised training samples not yet collected or approved.

## Verified repository state

- The raw-asset manifest lists 21 BMP payloads stored in the repository: 6 indexed originals (P mode) and 15 RGB derivatives.
- The raw-asset import workflow completed successfully and reported remote SHA-256 readback checks for all 21 image files.
- The Python training preparation tests passed in GitHub Actions run [51287504928](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51287504928).
- A recursive repository-tree review at this branch head found no exported training-pair JSON files and no populated `training/samples/` directory.
- Therefore, no final dataset index, train/validation split, or trained model is claimed by this review.

## Existing pair-export contract

The desktop application contains a training-pair exporter and command. It exports a source map and a separately selected target map to JSON. The exporter rejects a pair unless both maps have exactly the same ordered RGBA palette. It serializes integer palette indices, dimensions, density, and region metadata.

The Python preparation tool validates this schema and groups samples by `projectName` when assigning train/validation splits. This prevents samples with the same project name from crossing the split boundary, but it does not determine whether a source/target pair is visually or semantically correct.

## Important limits for the 21 raw BMP files

- The indexed originals and RGB derivatives are useful raw evidence, but an RGB derivative does not contain the original palette-index IDs.
- Nearest-palette reconstruction can create candidate index labels; it cannot prove the original knot indices or establish an approved training target.
- The preliminary geometric and palette audits are not final pair approvals.
- Do not automatically turn all 15 derivatives into supervised targets. Each candidate requires visual registration review and explicit pair approval.
- Any resizing or warping of discrete palette-index maps must use nearest-neighbor only. Do not blur, smooth, or use ordinary interpolation.

## Next safe step

Create a visual-review package from the actual repository BMPs (original, derivative, registered comparison, and disagreement/overlap diagnostics), then record human approval or rejection per candidate. Only approved pairs should be exported through the lossless application exporter and passed to `training/prepare_dataset.py`.

**Conclusion:** the storage and validation infrastructure is in place, but the project is not yet ready to claim a verified supervised training dataset.
