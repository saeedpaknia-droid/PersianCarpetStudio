# Multi-task palette U-Net: baseline comparison

Date: 2026-12-24  
Experiment branch: `experiment/multitask-unet-restoration`  
Training run: [51680151455](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51680151455)  
Source commit: `46e8693aa19b3e2ee84664f6e8a249433128a2a5`  
Artifact: `experimental-multitask-palette-unet` (artifact ID `17806846036`)

## Result

The workflow completed successfully. The selected checkpoint was from epoch 24, trained on 8,000 synthetic examples generated from five projects.

| Task | Model pixel accuracy | Baseline pixel accuracy | Difference |
|---|---:|---:|---:|
| Upscale | 44.67% | 81.50% nearest-neighbor | -36.83 percentage points |
| Inpaint | 39.81% | 53.13% most-frequent visible palette index | -13.32 percentage points |

Evaluation covered 262,144 target pixels for upscale and 30,262 missing pixels for inpainting. The inpainting baseline is intentionally simple; it is not a sophisticated carpet-aware restoration method.

## Dataset and limitations

- Training projects: Moris, Anahita, FourBag, Hamedan, Golestani.
- Calibration project: Heris.
- Independent final-test project: Derakhti.
- Synthetic degradation and masks only; no reviewed damaged/restored image pairs.
- Only one calibration project and one independent final-test project.
- Checkpoint is PyTorch only; no ONNX export or desktop integration.

## Decision

**Do not integrate this checkpoint into the desktop application.** It underperforms the matched baseline on both tasks. Increasing epochs alone is not justified by these results.

The next research step should improve the data and task formulation: collect reviewed original/damaged/restored examples where possible, create more realistic and varied degradation masks, expand project-level evaluation, and establish stronger non-neural restoration baselines before training another candidate.

This report records an experimental result, not a production model approval.
