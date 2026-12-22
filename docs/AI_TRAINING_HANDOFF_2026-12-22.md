# AI Training Handoff — 2026-12-22

This document records the verified software status and the first real carpet-map sample set so another ChatGPT session can continue without relying on chat history.

## 1. Repository and code status

- Repository: https://github.com/saeedpaknia-droid/PersianCarpetStudio
- Default branch: `main`
- Base commit at handoff preparation: `90961f9bcc005c7681c5a78da64c3cb9a1cfaada`
- PR #51, "Avoid duplicate ONNX logits allocation during AI Resize", is merged.
- PR #51 head: `6c8475c30ee0a58bc5ccc777b695bdafe2540055`
- PR #51 merge commit: `90961f9bcc005c7681c5a78da64c3cb9a1cfaada`
- CI run `51107668102`: both `build-and-test` and `onnx-training-smoke` completed successfully.

### AI-related implementation already in the repository

- Paired carpet-map export format for source/target examples (PR #32 and UI export support PR #33).
- ONNX model manifest/checksum validation and ONNX runtime graph validation (PRs #34 and #36).
- Exact-palette ONNX inference engine (PR #43).
- AI Resize pipeline, dataset preparation, evaluation scaffolding, and preservation of yarn/region metadata (PR #45).
- Trainable palette-aware model architecture, training CLI, ONNX export, and dynamic-shape verification (PR #46).
- End-to-end synthetic ONNX training/export smoke test (PR #47).
- Paired dataset audit tool (PR #48).
- Held-out model evaluator against nearest-neighbor baseline (PR #49).
- 128 MiB inference output memory guard (PR #50).
- Direct ONNX tensor consumption to avoid a duplicate full-size logits allocation (PR #51).

Important: the smoke tests validate the training/export pipeline on synthetic data. They do NOT establish that the model has learned Persian carpet patterns.

## 2. First real dataset candidate — map 1

The user confirmed that all six TechnoFarsh resize outputs listed below correspond to the same original file, named `golestani orginal.bmp`.

Original map details recorded from the previous inspection:
- Dimensions: 2000 × 2800
- Format: BMP
- Mode: indexed/palette (P)
- Distinct used colors: 43

### Six TechnoFarsh output files

All six output files were inspected in the current conversation runtime:
- BMP format
- RGB mode (not indexed/palette mode)
- 43 distinct RGB colors in each output
- Their sets of distinct RGB colors were reported identical across all six outputs.

| # | Exact uploaded filename | Dimensions | TechnoFarsh operation ID |
|---|---|---:|---|
| 1 | `TechnoFarsh_Resize_1000269231_2000x2800_2400x3200_20261221_16-48-01.bmp` | 2400 × 3200 | 1000269231 |
| 2 | `TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp` | 2000 × 2000 | 1000269231 |
| 3 | `TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp` | 600 × 900 | 1000076320 |
| 4 | `TechnoFarsh_Resize_1000076320_2000x2800_1610x2396_20261216_09-27-54.bmp` | 1610 × 2396 | 1000076320 |
| 5 | `TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp` | 1217 × 1610 | 1000076320 |
| 6 | `TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp` | 1000 × 1500 | 1000076320 |

The user explicitly confirmed that all six outputs belong to the same original map. The two operation IDs differ; preserve both IDs as metadata and do not assume they indicate different source designs.

## 3. Dataset status — not yet ready for training

Status: **candidate pair set identified; validation and packaging not yet completed**.

What has NOT yet been done:
- The original BMP binary was not available in the active processing runtime at the end of the conversation; user was asked to upload `golestani orginal.bmp` again.
- No exact pixel-by-pixel comparison against the original has been run for these six outputs.
- RGB colors have not yet been mapped back to the original indexed palette indices.
- No prepared dataset sample JSON files have been created from this map.
- No dataset audit has been run on this real sample.
- No model has been trained on this map or any other real carpet map.
- No production model weights/checkpoint are available.

Do not state that this sample is already included in the training dataset. It is currently a confirmed source/output relationship and a dataset candidate only.

## 4. Immediate next steps for the next session

1. Ask the user to upload the original `golestani orginal.bmp` again if it is not present as an accessible attachment.
2. Confirm all seven BMP files are available; use the exact six filenames above for the outputs.
3. Inspect image dimensions, BMP modes, palette entries, transparency/alpha if present, and color sets.
4. Build a deterministic color-to-palette-index mapping from the original indexed palette. Verify every output RGB color maps unambiguously to one original palette entry; if any ambiguity or new color exists, stop and report it rather than guessing.
5. Compare the original and each output at pixel/knot level using the repository's exact dataset schema and conventions. Record source dimensions, target dimensions, palette indices, RGBA values, and any supported region metadata.
6. Generate paired dataset examples using the existing training preparation/export tools. Keep this one original map/project in a single split; do not leak resized variants of the same original into both train and validation.
7. Run the dataset audit. Review warnings, duplicate pairs, unchanged pairs, palette usage, and project-level split.
8. Only after the real data passes validation, run a small CPU training experiment, export ONNX, and evaluate on a held-out project/map. With only one original design, treat results as a pipeline experiment, not evidence of generalization.
9. Ask the user for additional diverse original/converted map pairs before claiming useful general-purpose carpet reconstruction quality.

## 5. User requirements and guardrails

- User is a beginner programmer and expects the assistant to handle repository work where possible.
- Continue in small, connected steps; avoid repeatedly asking the user to say "continue".
- Preserve exact knot/palette data. Never blur, smooth, or interpolate RGB values as a substitute for discrete knot indices.
- AI Resize must preserve yarn profiles/stock movement records and scale region bounds as implemented.
- Distinguish deterministic resize heuristics from learned AI inference.
- Never claim a trained model exists until real training data has been used, a checkpoint has been produced, and evaluation results have been inspected.
- If any source image or output is missing, ask for that exact file rather than fabricating a substitute.
