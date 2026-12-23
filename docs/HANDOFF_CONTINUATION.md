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

- Six-design audit report commit `ac085ec9cb7c442e604c5bb3b67747ba6455d8f1` triggered run `51265805101`, completed with conclusion `success`; the `training-tests` job and Python unit-test step passed.
- Previous handoff update commit `3162576f79fee5d084bd430241aedcfa0c742d70` also passed CI in run `51258450878`.
- Current handoff documentation commit `bf32a7a6db7304a4be7a335ab6b5ca5d391539d9` triggered run `51265865116`; it was queued at the last status check.
- CI success validates repository tests. It does not certify image-pair alignment, source provenance, training-data acceptance, final dataset creation, or model quality.

## Existing project files

The following files were checked on the working branch:

- `training/prepare_dataset.py` — validates exported training pairs and splits by project name.
- `training/README.md` — describes the paired-map export schema and preparation pipeline.
- `training/audit_bitmap_pair.py` — nearest-original-palette audit for an indexed original BMP and RGB derivative.
- `training/register_bitmap_pair.py` — SIFT/ORB feature-homography mode plus opt-in `--transform-mode dimension-scale` for verified full-canvas resizes. The default remains `feature-homography`.
- `docs/audits/maps-01-to-04-dimension-scale-registration-review.md` — earlier four-design registration comparison.
- `docs/audits/maps-01-to-06-preliminary-palette-and-registration-audit.md` — current six-design, 15-pair palette and registration audit, including SIFT comparison and Hamedan/Heris regional checks.
- `docs/audits/maps-01-to-04-provenance-readiness.md` — metadata triage of aspect-ratio changes and provenance blockers for all ten pairs.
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

- The latest uploaded `Gali.zip` was reopened and verified by SHA-256 `c6c35c05b5e2baf9d5bec1a16cc7f1e3167dff549fe81a6ef2cee72064d664fd`. It contains 21 BMP files: six indexed/P originals and 15 RGB derivatives across Golestani, FourBag, Anahita, Derakhti, Hamedan, and Heris.
- The new six-design audit is recorded in `docs/audits/maps-01-to-06-preliminary-palette-and-registration-audit.md`. It combines palette membership, dimension-scale agreement, SIFT homography agreement, and regional checks. All 15 pairs remain unresolved; none is finally accepted or rejected.
- The committed feature-homography CLI was executed for all ten pairs with JSON, registered indexed BMP, overlay, overlap mask, and index-difference PNG. Its current measurements are included in `docs/audits/maps-01-to-04-dimension-scale-registration-review.md`. The older geometric-registration preliminary audit records a separate earlier experimental batch; do not mix its figures with the current batch.
- The committed CLI mode `--transform-mode dimension-scale` was executed on all ten pairs; all ten commands completed successfully. The exact local script copy used for execution matched Git blob SHA `a6547fd93b60174091e0f6601d5b0456ccabfead`. It wrote per-pair JSON, registered indexed BMP, overlay, overlap mask, and difference image. All image pixel arrays and index-agreement counts were compared with the earlier candidate batch and matched exactly. The transform uses original/derivative dimensions and center-aligned pixel coordinates; it assumes the derivative is the whole original canvas resized, without crop/padding/rotation/local edits.
- Dimension-scale index agreement ranged from 49.36% to 99.34%; it was higher than the feature-homography score for all ten pairs. The full table and caveats are in `docs/audits/maps-01-to-04-dimension-scale-registration-review.md`.
- A 3×3 regional consistency check was also completed. The within-pair spread between the lowest and highest cell was 0.3–5.1 percentage points across the ten pairs. This supports broad spatial consistency but is not a substitute for motif-level visual review; regional results are in `regional_agreement.csv` in the output bundle.
- The dimension-scale mode is now an opt-in option in the repository. Implementation: `420b6bcd`; transform tests: `3f6f3279`; the initial implementation CI run `51181607286` passed (later CI runs are listed in the CI status section).
- A downloadable local output bundle is named `PersianCarpet_DimensionScale_Review.zip`; it contains the exact CLI outputs and raw CLI JSON reports for all ten pairs, comparison and regional-review tables, contact sheets, and integrity checks.

## Provenance review and branch integration status

- A metadata-only provenance-readiness report was added at `docs/audits/maps-01-to-04-provenance-readiness.md`. It records the aspect-ratio change, X/Y scale-factor difference, and dimension-scale index-agreement score for each pair.
- All ten pairs remain unresolved. None is accepted or rejected based on metadata alone. The most important source-history checks are Golestani 2000×2000 (40.00% aspect-ratio change) and Anahita 1628×2171 (11.76%).
- The dimension-scale transform has 100% canvas overlap by construction; this is not independent evidence that the derivative preserved the full original canvas.
- The prior handoff records that diagnostic outputs were generated in an earlier session, but the original `Gali.zip` and generated result bundle are not present in the current workspace. Full-resolution visual review must not be marked complete until those image files are reopened.
- **Branch divergence:** at the comparison made on 2026-12-23 (provenance-review commit `b1a0cb23c7cb0c0ec48cf041d8c7f803f88fd247`), this working branch was 47 commits ahead and 13 commits behind `main`, with merge base `d07d822e93e31cebbf2d3f8122a2b85ba88ec62d`. `main` contains newer training audit/model/evaluation files, while this branch has its own divergent versions of some training files. No merge or rebase has been performed. Review the overlap before syncing; do not blindly merge.

## Next steps

1. Reopen `Gali.zip` and the diagnostic output bundle in an available workspace; confirm whether each derivative is a full-canvas resize with no crop, padding, rotation, or local edits.
2. Review the dimension-scale overlays and difference images at full resolution, checking borders, corners, central medallions, repeated motifs, and palette-index semantics. Mark each pair accepted, rejected, or unresolved.
3. Do not treat low agreement on strongly downscaled maps as automatic proof of misalignment; downsampling discards source pixels. Assess whether the intended training task can use that resolution and its information loss.
4. For any accepted pairs, preserve the original palette-index meaning and record the source hashes, transform parameters, overlap, agreement, and visual-review decision.
5. Keep every derivative of one carpet design in the same project-level split to prevent leakage.
6. Only after enough diverse, verified pairs exist should the final dataset be built and training considered.



## Six-design / 15-pair update — 2026-12-23

- Added Hamedan (3 derivatives) and Heris (2 derivatives), following the user's folder mapping: `hamadan orginal.bmp` is the Hamedan original; `heris orginal.bmp` is the Heris original.
- All six reference images are Indexed/P; all 15 derivatives are RGB. RGB derivatives do not contain the original palette-index IDs. The audit reconstructs candidate labels by nearest used original-palette RGB color; this mapping must be treated as generated labels, not as recovered raw index IDs.
- The six used palettes have no duplicate RGB colors among their used indices. This removes exact-color ambiguity within each palette, but does not restore index IDs from the RGB derivatives.
- Dimension-scale registration and SIFT/RANSAC feature homography were compared for all 15 pairs. SIFT parameters: max grayscale dimension 512 px, 12,000 feature cap, BFMatcher KNN, Lowe ratio 0.75, RANSAC threshold 4 px. Warping of discrete indices uses nearest-neighbor only.
- SIFT metrics for the five new Hamedan/Heris pairs were executed during this review. Their dimension-scale agreement was 82.14%, 91.80%, and 97.61% for Hamedan 3/6/12; and 89.71% and 96.82% for Heris 6/12. Corresponding SIFT agreement was 71.00%, 85.29%, 93.85%, 76.84%, and 84.39%.
- Regional 3×3 agreement spreads for Hamedan 3/6/12 were 15.26, 6.76, and 2.10 percentage points; for Heris 6/12 they were 3.35 and 1.42 pp. Hamedan 3 is a priority for visual review because its regional spread is high.
- Better numerical candidates for the next manual-review pass include Hamedan 12, Heris 12, FourBag, Derakhti, and Golestani 2400×3200. This is not approval for training.
- Current output bundle: `PersianCarpet_6Designs_15Pairs_Complete_Review.zip` (created locally in the active session). It includes dimension-scale outputs for all 15 pairs and SIFT diagnostic outputs for the five new pairs, combined metrics, regional metrics, and side-by-side overlays.
- No final dataset has been built and no model has been trained with these 15 pairs.
- CI for audit report commit `ac085ec9cb7c442e604c5bb3b67747ba6455d8f1` is confirmed successful in run `51265805101`. CI for this handoff update is run `51265865116`; recheck its status if needed.

## Important carry-over instruction

Continue in Persian and explain steps clearly for a beginner. Do not repeatedly ask whether to continue. Do not claim a script was executed, a report was committed, a dataset was finalized, or a model was trained unless the action actually succeeded and was verified. The branch above is the working branch; do not assume changes are merged into the default branch.


## Raw image asset storage status — 2026-12-23

- The six-design source inventory is recorded in `data/raw/manifest.json`; it lists 21 BMPs (6 indexed/P originals and 15 RGB derivatives), their dimensions, known file hashes, and the original `Gali.zip` SHA-256.
- Actual image payloads were not found in the current workspace, the working branch, `main`, the dataset-audit/training-pair-export branches, or the inspected GitHub Actions artifacts. The image data is therefore **not yet stored in the repository**.
- A storage-status report is committed at `docs/audits/raw-assets-storage-status.md`. `data/raw/README.md` documents the canonical layout and integrity rules; `.gitattributes` marks image/archive files as binary.
- Do not create placeholder images or reconstruct source BMPs from reports. Do not mark the dataset as ingested until the actual 21 files are committed, read back from GitHub, and verified by SHA-256.
- Continue by searching available repository/workspace artifacts for the original binary payloads before considering any new source request. Keep the user’s instruction not to ask for another upload.


## Gali archive import helper — 2026-12-23

- The exact uploaded `/mnt/data/Gali.zip` was reopened. SHA-256: `c6c35c05b5e2baf9d5bec1a16cc7f1e3167dff549fe81a6ef2cee72064d664fd`; archive size: 11,969,507 bytes; ZIP CRC passed; all 21 BMPs decoded successfully. Total BMP payload: 119,780,594 bytes.
- All 21 archive-member checksums, byte sizes, dimensions and modes match `data/raw/manifest.json`.
- Direct binary upload from this session is blocked: the container cannot resolve `github.com`; the connected GitHub actions expose text/Git object operations but no local-file upload or Git LFS upload operation.
- Added `training/import_raw_gali_archive.py`. From a clean checkout of this branch with Git, Python 3.10+ and Pillow installed, run:
  `python training/import_raw_gali_archive.py --archive Gali.zip`
  then
  `python training/import_raw_gali_archive.py --archive Gali.zip --push`
- The script preserves original BMP bytes and indexed palettes, checks the archive and per-file hashes/mode/dimensions, commits/pushes on the required branch/repository, fetches the branch, checks all 21 remote blob hashes, and only then marks the manifest `raw_assets_ingested_verified`.
- Until that command has run successfully in a GitHub-connected local checkout, the binary payload status remains `source_verified_payload_not_uploaded`; the dataset is not yet ingested and no model has been trained.
