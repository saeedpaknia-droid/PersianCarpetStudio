# Persian Carpet AI Studio — Training Session Handoff
Date: 2026-12-22

This document records the current development and data-collection checkpoint so a new ChatGPT conversation can continue without relying on the previous chat.

## Repository and project
- Repository: https://github.com/saeedpaknia-droid/PersianCarpetStudio
- Visibility: Private
- Default branch: main
- Product: Persian Carpet AI Studio
- Primary target: Windows 10/11 x64; WPF/.NET application.
- Core requirement: preserve discrete carpet-knot cells and exact palette indices; do not use blur, smoothing, or RGB interpolation for map reconstruction.

## Development status at this checkpoint
Merged implementation already in main includes:
- Exact-palette ONNX inference engine and AI Resize workflow.
- Dataset pair export format and export UI command.
- Trainable palette-aware model architecture, training CLI, ONNX export and dynamic-shape runtime verification.
- Synthetic end-to-end training/export smoke test in CI.
- Dataset quality audit (project-aware train/validation split, duplicate/identity pair warnings, palette and dimension statistics).
- Held-out quality evaluator comparing model output against nearest-neighbor resize baseline.
- ONNX inference memory budget guard (128 MiB raw logits tensor).
- Direct ONNX tensor consumption to avoid allocating a second full-size logits array.

Important pull requests:
- #32/#33: paired carpet-map training data export and UI command.
- #43: exact-palette ONNX inference engine.
- #45: AI Resize pipeline, dataset preparation and evaluation integration.
- #46: trainable model architecture, training CLI and ONNX export.
- #47: end-to-end synthetic training/export smoke test.
- #48: paired dataset quality audit.
- #49: held-out model quality evaluation.
- #50: ONNX output memory guard.
- #51: duplicate logits allocation removed; CI passed and PR merged on 2026-12-22.
PR #51 merge commit: 90961f9bcc005c7681c5a78da64c3cb9a1cfaada.
PR #51 CI run 51107668102: build-and-test SUCCESS; onnx-training-smoke SUCCESS.

## AI model truth / limitations
- The repository contains a trainable baseline model and working training/export pipeline.
- No production model weights have yet been trained on real Persian carpet maps.
- Synthetic CI smoke tests validate the training and ONNX export path only; they do not prove carpet-design quality.
- Real-world quality evaluation requires representative, correctly paired carpet-map examples and held-out projects.
- Do not claim that the model has learned Persian carpet patterns until training on real data and held-out evaluation have been completed.

## First training sample — Map 1
User confirmed that all six TechnoFarsh resize outputs belong to the same original file, named 'golestani orginal.bmp'.

Original map details previously reported in the conversation:
- Dimensions: 2000 x 2800 pixels.
- BMP, indexed/palette color mode (P).
- 43 used colors.
- The original file is currently not accessible in the active processing runtime and must be uploaded again before creating verified training pairs.

Six transformed BMP files were received and inspected in the active runtime. Each has 43 distinct RGB colors; all six share the same set of RGB colors. They are RGB-mode BMP files, not indexed-mode BMP files. Their palette indices must therefore be reconstructed/matched against the original palette; do not assume RGB storage retained the original palette index ordering.

| # | Received filename | Dimensions | TechnoFarsh operation ID |
|---|---|---:|---|
| 1 | TechnoFarsh_Resize_1000269231_2000x2800_2400x3200_20261221_16-48-01.bmp | 2400 x 3200 | 1000269231 |
| 2 | TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp | 2000 x 2000 | 1000269231 |
| 3 | TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp | 600 x 900 | 1000076320 |
| 4 | TechnoFarsh_Resize_1000076320_2000x2800_1610x2396_20261216_09-27-54.bmp | 1610 x 2396 | 1000076320 |
| 5 | TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp | 1217 x 1610 | 1000076320 |
| 6 | TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp | 1000 x 1500 | 1000076320 |

The user explicitly confirmed all six transformed outputs correspond to the same original map, despite two different operation IDs. Treat them as six output variants for Map 1, but preserve their operation IDs as metadata rather than assuming they were produced in one identical processing session.

## Immediate next actions
1. Ask the user to upload 'golestani orginal.bmp' again; do not ask them to re-send the six transformed images unless those files are no longer available.
2. Inspect the actual original BMP bytes: dimensions, mode, palette table, used palette entries, transparency/reserved palette bytes if relevant, and exact pixel-index usage.
3. For each transformed RGB BMP, build a deterministic RGB-to-original-palette-index mapping. Verify every output RGB color maps unambiguously to an original palette entry; if not, report the unmatched/ambiguous colors and stop that pair from training.
4. Verify source/output relationship and image orientation. Create six paired dataset records with project/map ID metadata and transformation dimensions. Avoid splitting variants of the same original map across both train and validation sets; split by source project/map to prevent leakage.
5. Run dataset preparation and training/audit_dataset.py; inspect warnings and report exact pair counts, dimensions, palette usage, duplicate/identity pairs.
6. Only after audit passes, run a small real-data training experiment, export ONNX, and evaluate on held-out maps. With only one original design, treat results as a pipeline/overfit experiment, not evidence of generalization.
7. Request more original maps and corresponding converted outputs from distinct designs/projects before claiming robust training.

## User workflow preferences
- User is a beginner in programming and wants the assistant to handle repository implementation and commands as much as possible.
- Continue in small, concrete steps without repeatedly asking the user to type 'ادامه بده'.
- Be transparent about actual repository actions, CI status, model-training status and missing data.
- The user wants to see practical results and accurate progress, not invented background work or inflated percentages.
