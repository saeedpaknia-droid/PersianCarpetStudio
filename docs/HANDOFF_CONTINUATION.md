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

- GitHub Actions workflow `Python Training Pipeline Tests` completed successfully for commit `9da6d07d2b7b4003e4f52c14e395d82d7c724859` (run ID `51176380245`). Checkout, Python setup, dependency installation, and the unittest step all completed successfully.
- This confirms the current unit-test suite passes; it does not validate the full registration run, create the final dataset, or train a model.

## Existing project files

The following files were checked on the working branch:

- `training/prepare_dataset.py` — validates exported training pairs and splits by project name.
- `training/README.md` — describes the paired-map export schema and preparation pipeline.
- `training/audit_bitmap_pair.py` — nearest-original-palette audit for an indexed original BMP and RGB derivative.
- `training/register_bitmap_pair.py` — feature-based geometric registration audit tool (SIFT/ORB based); its committed version has not yet been run end-to-end against all ten uploaded carpet pairs. Separate experimental results exist and are documented, but must not be attributed to this script.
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

The registration tool now exists in `training/register_bitmap_pair.py`, but has not yet been executed on the carpet image pairs. Feature matching can fail on repetitive carpet motifs; any estimated transform must be inspected visually and validated against overlap and index agreement. Do not blindly accept a transform or score.

## Next steps

1. Reopen/read `training/register_bitmap_pair.py` and inspect its arguments and output schema.
2. Obtain the original BMPs and derivative BMPs again if they are not attached/available in the new conversation. The local `/mnt/data` upload paths from the previous conversation may not persist.
3. Run the committed registration script on each original/derivative pair and save machine-readable JSON reports plus registered indexed outputs; keep experimental results clearly separated.
4. Visually inspect overlays and masks, especially for repeated motifs and crop/aspect-ratio differences.
5. For each accepted alignment, calculate overlap-only exact index agreement and a confusion matrix between original palette indices and mapped derivative indices. Report coverage/overlap separately.
6. Keep all variants of Golestani in one project split; both Anahita variants in one split; and do the same for all variants of any other original.
7. Update the audit documentation with exact commands, software versions, hashes, transform parameters, overlap coverage, confusion matrices, and explicit limitations.
8. Only after sufficient diverse, verified paired maps exist should dataset preparation/training be considered.

## Important carry-over instruction

Continue in Persian and explain steps clearly for a beginner. Do not repeatedly ask whether to continue. Do not claim a script was executed, a report was committed, a dataset was finalized, or a model was trained unless the action actually succeeded and was verified. The branch above is the working branch; do not assume changes are merged into the default branch.
