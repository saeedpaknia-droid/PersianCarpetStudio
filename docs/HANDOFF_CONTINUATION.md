# Persian Carpet AI Studio — handoff for continuing in another ChatGPT conversation

**Last updated:** 2026-12-23  
**Repository:** https://github.com/saeedpaknia-droid/PersianCarpetStudio  
**Working branch:** `work/carpet-training-dataset-pipeline`

This document is the handoff point for a new conversation. Read it together with the linked audit reports and scripts before changing the project.

## Project status — do not overstate

- This is a preliminary dataset and pipeline audit, not a completed training dataset.
- No model has been trained in this work and no trained ONNX weights have been produced or validated.
- The small number of original designs is suitable for pipeline experimentation only, not claims of generalization.
- Do not approve any pair for training until geometric alignment, visual inspection, palette/index integrity, and provenance have been checked.
- Keep all variants derived from the same original design in the same project-level split to prevent leakage.
- Preserve discrete knot/palette indices. Do not use blur, smoothing, or ordinary interpolation as a substitute for index-preserving operations.

## CI status

- Latest code-and-documentation CI: run `51181607286`, commit `91c4c4030975d3602d733df53806f8f5e81f3b10`, conclusion `success`. The `training-tests` job and unit-test step passed.
- The previous optimization commit `05c0043feca2950f3367624e3c12a60d6af2bec4` also passed CI (run `51179956925`).
- CI success validates the unit-test suite, including the dimension-scale transform helper. It does not by itself certify image-pair alignment, approve training data, build the final dataset, or train a model.

## Existing project files

The following files were checked on the working branch:

- `training/prepare_dataset.py` — validates exported training pairs and splits by project name.
- `training/README.md` — describes the paired-map export schema and preparation pipeline.
- `training/audit_bitmap_pair.py` — nearest-original-palette audit for an indexed original BMP and RGB derivative.
- `training/register_bitmap_pair.py` — SIFT/ORB feature-homography mode plus opt-in `--transform-mode dimension-scale` for verified full-canvas resizes. The default remains `feature-homography`.
- `docs/audits/maps-01-to-04-dimension-scale-registration-review.md` — comparison of the ten feature-homography results with dimension-derived candidates.
- `docs/audits/maps-01-to-03-preliminary-audit.md` — preliminary audit of maps 1–3.
- `docs/audits/map-04-derakhti-preliminary-audit.md` — preliminary audit of map 4.

## Preliminary image groups already examined

### Map 4 — Derakhti

Original: `derkhti orginal.bmp`, 802×1132, indexed (P), 12 used colors.  
Derivative: `9derakhti.bmp`, 1181×1650, RGB, 45 colors.

- Original SHA-256: `f1e076c0c072d36e4fc2b2bb975b7817a29b18035d27fbe0de321bafa41b0c3c`
- Derivative SHA-256: `9e9536d0aa48da3dee9b6b8e7ffc82906195de07ee002a9827392b27f4882c66`
- Exact original-palette RGB membership: 92.0120083%.
- Direct nearest-neighbor resized index agreement: 93.5905373%.
- The detailed palette and error metrics are in the map-04 report.

### Maps 1–3

Three original designs and seven derivatives were examined:

1. **Golestani** — original 2000×2800 indexed, 43 colors; four derivatives: 1000×1500, 1217×1610, 1610×2396, 600×900.
2. **FourBag** — original 802×1132 indexed, 13 colors; derivative 945×1417.
3. **Anahita** — original 1089×1623 indexed, 9 colors; derivatives 1628×2171 and 922×1302.

Preliminary metrics (nearest used original palette RGB, then direct nearest-neighbor index comparison):

| Project | Derivative size | Exact original palette RGB % | Direct NN index agreement % | Max palette RGB distance |
|---|---:|---:|---:|---:|
| Golestani | 1000×1500 | 100.0000 | 71.0638 | 0 |
| Golestani | 1217×1610 | 100.0000 | 83.7996 | 0 |
| Golestani | 1610×2396 | 100.0000 | 92.4577 | 0 |
| Golestani | 600×900 | 100.0000 | 57.9467 | 0 |
| FourBag | 945×1417 | 95.0951 | 98.2706 | √3 |
| Anahita | 1628×2171 | 91.3442 | 89.6958 | 3 |
| Anahita | 922×1302 | 88.7623 | 92.4814 | 3 |

Interpretation caveat: Golestani derivatives use exactly the 43 colors in the original palette, but direct agreement is lower. Their aspect ratios differ from the original, so the low direct agreement must not be interpreted as damage without geometric registration. The same caveat applies to the other pairs.

SHA-256 values for maps 1–3 inputs:

- `4bagorginal.bmp`: `745e441d281eb3813c89c741f5846c7440aced33fbae3d4900c8a462140995f5`
- `4bag945.bmp`: `5ed70b0e7bce7b1c09c021321e08ba1f9a3a87bf07ec6b74ea1995fa25937724`
- `6anahitaorginal.bmp`: `ebac7c4839548ce5cab1f1057f3f71d3c2bbdc292272dfe506554ee2be8a5ba6`
- `12anahita.bmp`: `f891bd4f5bdf45db79cbb7556ce6c8246710fc56beb0cedd145e5c92b24aee12`
- `4anahita.bmp`: `54bffceeb370cb58f8e96f8b4687caac63642747f21e604bae4996e3f3fa2c22`
- `golestani orginal.bmp`: `4ab3a52582e257db922f323ae02ac06325915bb18c00457fba47c4fed96fab97`
- Golestani 1000×1500: `1d241793f9be6e4a2e045c8e49d028dc3222dd3cc3e8be29026442875eafed20`
- Golestani 1217×1610: `e7efae2dcc7bef6b6f5b94b68ff766ec88112168397a19699a54ca0cd3707dd6`
- Golestani 1610×2396: `2fcd4734df0234482cf2d6314b8cb26bdb148cbc22619fe22ff8ceb9ff077cd0`
- Golestani 600×900: `069263e006cb224b6c43b35d5923ff3b0d19f3f17324d81402f24d0ca14966c9`

## Audit method and known limitations

For each RGB derivative pixel, the preliminary audit selected the nearest used RGB color from the original indexed BMP palette using squared Euclidean RGB distance. Ties resolve to the first/lowest original palette index. The original index raster was resized directly to the derivative canvas with nearest-neighbor and compared pixelwise with the mapped derivative.

This is **not geometric registration**. No crop detection, perspective correction, translation/scale fitting, or motif alignment was included in the preliminary metrics.

The committed feature-homography CLI was executed on all ten carpet pairs using SIFT with a 512 px feature-detection maximum. The committed dimension-scale CLI mode was also executed on all ten pairs, with its source blob SHA verified against GitHub. Dimension-scale results improved exact index agreement for all ten, but that mode is valid only if each derivative is a full-canvas resize (no crop, padding, rotation, or local deformation). Both result sets remain preliminary. Inspect the full-resolution overlays, masks, and difference images; do not blindly accept a transform or score.

## Current registration batch

- The uploaded `Gali.zip` was reopened. It contains four indexed originals and ten RGB derivatives.
- The committed feature-homography CLI was executed for all ten pairs with JSON, registered indexed BMP, overlay, overlap mask, and index-difference PNG. Its current measurements are included in `docs/audits/maps-01-to-04-dimension-scale-registration-review.md`. The older geometric-registration preliminary audit records a separate earlier experimental batch; do not mix its figures with the current batch.
- The committed CLI mode `--transform-mode dimension-scale` was executed on all ten pairs; all ten commands completed successfully. The exact local script copy used for execution matched Git blob SHA `a6547fd93b60174091e0f6601d5b0456ccabfead`. It wrote per-pair JSON, registered indexed BMP, overlay, overlap mask, and difference image. All image pixel arrays and index-agreement counts were compared with the earlier candidate batch and matched exactly. The transform uses original/derivative dimensions and center-aligned pixel coordinates; it assumes the derivative is the whole original canvas resized, without crop/padding/rotation/local edits.
- Dimension-scale index agreement ranged from 49.36% to 99.34%; it was higher than the feature-homography score for all ten pairs. The full table and caveats are in `docs/audits/maps-01-to-04-dimension-scale-registration-review.md`.
- A 3×3 regional consistency check was also completed. The within-pair spread between the lowest and highest cell was 0.3–5.1 percentage points across the ten pairs. This supports broad spatial consistency but is not a substitute for motif-level visual review; regional results are in `regional_agreement.csv` in the output bundle.
- The dimension-scale mode is now an opt-in option in the repository. Implementation: `420b6bcd`; transform tests: `3f6f3279`; latest code/doc CI: run `51181607286`, success.
- A downloadable local output bundle is named `PersianCarpet_DimensionScale_Review.zip`; it contains the exact CLI outputs and raw CLI JSON reports for all ten pairs, comparison and regional-review tables, contact sheets, and integrity checks.

## Next steps

1. Confirm how each of the ten derivatives was created. Specifically, establish whether it is a full-canvas resize with no crop, padding, rotation, or local edits.
2. Review the dimension-scale overlays and difference images at full resolution, checking borders, corners, central medallions, repeated motifs, and palette-index semantics. Mark each pair accepted, rejected, or unresolved.
3. Do not treat low agreement on strongly downscaled maps as automatic proof of misalignment; downsampling discards source pixels. Assess whether the intended training task can use that resolution and its information loss.
4. For any accepted pairs, preserve the original palette-index meaning and record the source hashes, transform parameters, overlap, agreement, and visual-review decision.
5. Keep every derivative of one carpet design in the same project-level split to prevent leakage.
6. Only after enough diverse, verified pairs exist should the final dataset be built and training considered.

## Important carry-over instruction

Continue in Persian and explain steps clearly for a beginner. Do not repeatedly ask whether to continue. Do not claim a script was executed, a report was committed, a dataset was finalized, or a model was trained unless the action actually succeeded and was verified. The branch above is the working branch; do not assume changes are merged into the default branch.
