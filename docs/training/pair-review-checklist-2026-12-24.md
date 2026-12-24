# Human review checklist for the ten carpet image pairs

This checklist is for the ten non-excluded RGB derivatives in the 2026-12-24 diagnostic review. It is a human-review aid only. **All ten decisions remain pending** until a person inspects the full-resolution original and derivative and explicitly records a decision.

## How to review

For each pair, compare the original indexed BMP with the derivative and inspect the registered overlay and difference image from the `carpet-pair-visual-review` artifact. Check all of the following:

- The same complete carpet design is present; no crop, padding, rotation, or missing edge.
- Medallion, corner pieces, border bands, repeated motifs, and their relative positions correspond.
- Motif boundaries and narrow details are not materially altered or lost.
- The apparent scale change is consistent across the whole image; no local warp or perspective change.
- Any color/index disagreement is understood; a high aggregate agreement percentage is not sufficient by itself.

Choose exactly one outcome per pair:
- `approved`: visually verified as a valid source/target pair for the intended reconstruction task.
- `rejected`: the pair is not a valid match or has material geometric/design differences.
- `needs-review`: uncertain; do not use for supervised training.

Do not approve from the percentage alone. The RGB derivative does not contain recoverable original palette-index labels. Even an approved visual pair must be exported through the application's lossless paired-map exporter before it can become a supervised training sample.

## Candidate pairs

The percentage is registered palette-index agreement from the diagnostic report. It is **not AI accuracy** and does not establish ground truth.

| # | Design | Indexed original | RGB derivative | Agreement | Current decision |
|---:|---|---|---|---:|---|
| 1 | Anahita | `6anahitaorginal.bmp` | `12anahita.bmp` | 94.42% | pending |
| 2 | Anahita | `6anahitaorginal.bmp` | `4anahita.bmp` | 88.45% | pending |
| 3 | Derakhti | `derkhti orginal.bmp` | `9derakhti.bmp` | 96.94% | pending |
| 4 | FourBag | `4bagorginal.bmp` | `4bag945.bmp` | 99.34% | pending |
| 5 | Golestani | `golestani orginal.bmp` | `TechnoFarsh_Resize_1000076320_2000x2800_1610x2396_20261216_09-27-54.bmp` | 88.08% | pending |
| 6 | Golestani | `golestani orginal.bmp` | `TechnoFarsh_Resize_1000269231_2000x2800_2400x3200_20261221_16-48-01.bmp` | 95.67% | pending |
| 7 | Hamedan | `hamadan orginal.bmp` | `12hamedan.bmp` | 98.34% | pending |
| 8 | Hamedan | `hamadan orginal.bmp` | `6hamedan.bmp` | 91.85% | pending |
| 9 | Heris | `heris orginal.bmp` | `12heris.bmp` | 97.08% | pending |
| 10 | Heris | `heris orginal.bmp` | `6heris.bmp` | 89.59% | pending |

Unweighted mean agreement: **93.98%** (minimum 88.08%, maximum 99.34%).

## Recording decisions

From the repository root, record each reviewed decision with the exact derivative filename:

```bash
python training/record_pair_decision.py \
  --design "FourBag" \
  --derivative "4bag945.bmp" \
  --decision needs-review \
  --reviewer "reviewer-id" \
  --rationale "Describe the visual checks and any remaining uncertainty."
```

Replace `needs-review` with `approved` or `rejected` only when justified by the visual inspection. The tool verifies both raw files against manifest SHA-256 values and refuses to silently overwrite an existing decision. Store the resulting `data/curation/pair-decisions.json` in version control after review.

## Excluded files

The five user-excluded derivatives remain excluded from review, candidate generation, metrics, and training. This checklist does not change that exclusion.

## Training gate

Do not start supervised training from these RGB derivatives or from synthetic index-preserving resize candidates. Training may use only lossless paired maps exported from visually approved pairs, with whole carpet projects kept in a single dataset split. Until then, the experimental ONNX model remains the synthetic self-supervised baseline.
