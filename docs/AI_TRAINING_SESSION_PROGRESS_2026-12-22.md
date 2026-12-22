# Persian Carpet AI Studio — Session Progress / Continuation Note
Date: 2026-12-22

This note supplements (and for current sample-collection status supersedes) `docs/AI_TRAINING_HANDOFF_2026-12-22.md`. It is intended to let a new ChatGPT session continue from the current point without relying on chat history.

## 1. Repository and existing engineering status

- Repository: https://github.com/saeedpaknia-droid/PersianCarpetStudio
- Existing handoff branch: `docs/ai-training-handoff-2026-12-22`
- Existing engineering handoff: `docs/AI_TRAINING_HANDOFF_2026-12-22.md`
- PR #53 was previously inspected and reported as open/not merged; verify its current status before acting.
- The existing handoff documents ONNX training/export infrastructure and synthetic smoke-test success. Synthetic smoke tests are not evidence of learning real carpet patterns.
- No real-map model training, production checkpoint, or final validated real-world dataset has been completed.

## 2. User workflow and requirements

The user is collecting map pairs in order:
1. Send one original map.
2. Assistant inspects the original and asks for its modified/TechnoFarsh outputs.
3. Assistant compares the outputs with that original.
4. Only then request the next original map.

Continue in Persian and in small connected steps. Do not ask for map 4 until the Anahita set has been properly validated and the user is ready. Do not ask the user to resend files that are still accessible. Do not claim training or dataset packaging is complete when it is not.

## 3. Samples received so far

### Map 1 — Golestani

- Original filename: `golestani orginal.bmp`
- Original previously inspected: BMP, 2000 × 2800, indexed/palette (P), 43 used colors.
- Six modified TechnoFarsh outputs were received. Their exact filenames and dimensions are listed in the earlier handoff file.
- The prior conversation gave approximate exact-pixel comparison percentages after resizing the outputs to original dimensions: 2400×3200: 95.67%; 2000×2000: 89.46%; 1610×2396: 88.08%; 1217×1610: 75.49%; 1000×1500: 70.77%; 600×900: 49.36%.
- These percentages are chat-reported preliminary figures only. The comparison script, resize convention, alignment method, and outputs were not saved as reproducible artifacts. Recompute them from the original and all six outputs before relying on them for dataset acceptance.
- The 2000×2000 variant has a substantially different aspect ratio and must be checked for geometric distortion/cropping.

### Map 2 — Four Bagh

- Original filename: `4bagorginal.bmp`
- Original details reported from inspection: BMP, 802 × 1132, indexed/palette (P), 13 used colors.
- One modified file received: `4bag945.bmp`
- Modified details reported: BMP, 945 × 1417, RGB, 56 distinct colors.
- Prior conversation reported 93.64% exact-pixel agreement after resizing to original dimensions and 99.34% after mapping to the nearest original palette color. These are preliminary chat-reported values; no reproducible script, mapping table, or alignment artifact was saved. Recompute and verify before use.
- The RGB output's 56 colors versus 13 source colors requires explicit deterministic palette mapping and ambiguity checks; do not silently assume all colors map safely.

### Map 3 — Anahita

Three files are present in the current runtime and were directly inspected with Pillow:

| Role | Exact filename | Dimensions | BMP mode | Distinct used colors |
|---|---|---:|---|---:|
| Original | `6anahitaorginal.bmp` | 1089 × 1623 | P (indexed/palette) | 9 |
| Modified 1 | `12anahita.bmp` | 1628 × 2171 | RGB | 73 |
| Modified 2 | `4anahita.bmp` | 922 × 1302 | RGB | 66 |

Original's used indexed palette entries, in index order:
- 0: #DAAEAF
- 1: #1D2345
- 2: #1CC2E5
- 3: #053903
- 4: #EDEBC8
- 5: #FFCC00
- 6: #C4A665
- 7: #4C3A20
- 8: #721807

Prior conversation reported these preliminary figures, after resizing each modified image to original dimensions:
- `12anahita.bmp`: 85.36% exact-pixel agreement; 91.34% of pixels reportedly matched one of the nine original colors.
- `4anahita.bmp`: 79.43% exact-pixel agreement; 88.76% reportedly matched one of the nine original colors.
- As with maps 1 and 2, these figures have no saved reproducible method or artifacts. Recompute before accepting the pairs. The two outputs have aspect ratios different from the original; assess geometry/alignment before pixel metrics.

## 4. Current inventory

- 3 original maps received.
- 9 modified outputs received: 6 Golestani + 1 Four Bagh + 2 Anahita.
- This is a sample inventory only. It is not yet a prepared, audited, or accepted training dataset.
- The files have not been committed to the repository as image assets by this note.

## 5. Required next actions

1. Reopen this note and the original engineering handoff before continuing.
2. Confirm exact current repository/branch/PR state.
3. Ensure the source BMPs and all modified BMPs are accessible. If not, ask only for the specific missing file(s).
4. Build a reproducible analysis script/report for each map pair:
   - verify dimensions, mode, bit depth, palette entries, used colors, alpha/transparency, and file hashes;
   - determine whether the modified output preserves the full source canvas, has been cropped, padded, stretched, or otherwise transformed;
   - estimate/verify geometric alignment before comparing pixels;
   - map RGB colors to original palette indices deterministically; detect ties, unmapped colors, and ambiguity;
   - report exact index agreement, color agreement, per-color confusion, and geometry separately;
   - save commands, script version, and machine-readable results so percentages can be reproduced.
5. Inspect repository dataset schema and existing preparation/audit commands before generating examples. Do not invent a new schema if an existing one applies.
6. Keep all variants from one original design in the same project-level split to prevent train/validation leakage.
7. Run the existing real-data dataset audit. Resolve warnings before training.
8. Only after data is accepted, run a small real-data experiment, export ONNX, and evaluate against the nearest-neighbor baseline on a held-out original design.
9. Ask for additional diverse original maps and their modified outputs before making generalization claims.

## 6. Guardrails

- Preserve discrete carpet knot/palette indices. Do not use blur, smoothing, or ordinary interpolation as a replacement for discrete index data.
- Distinguish aspect-ratio changes and possible cropping from ordinary resizing.
- Distinguish palette color-count differences from genuine new semantic colors.
- Never count resized variants of the same original as independent designs.
- Do not claim that a model has learned Persian carpet patterns until real training, checkpoint creation, and held-out evaluation have actually happened.
- Keep the original file names and map grouping as provenance metadata.
