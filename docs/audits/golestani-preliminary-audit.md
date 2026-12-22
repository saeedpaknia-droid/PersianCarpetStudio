# Preliminary audit: Golestani carpet map

Status: technical pre-audit only. This report covers the original indexed BMP and the two output BMPs attached for this audit. It does not approve training pairs or demonstrate model training.

## Original bitmap
- File: `golestani orginal.bmp`
- Dimensions: 2000 × 2800
- Mode: indexed BMP (P)
- Used palette colors: 43
- SHA-256: `4ab3a52582e257db922f323ae02ac06325915bb18c00457fba47c4fed96fab97`

## Output results

| Output | Dimensions | Exact original-palette RGB | Direct NN index agreement | Max nearest-palette RGB distance | Relative aspect-ratio difference |
|---|---:|---:|---:|---:|---:|
| TechnoFarsh resize 1000×1500 (2026-12-16 09:38:19) | 1000 × 1500 | 100.0000% | 71.0638% | 0 | 6.6667% |
| TechnoFarsh resize 1217×1610 (2026-12-16 14:16:12) | 1217 × 1610 | 100.0000% | 83.7996% | 0 | 5.8261% |

## Method
Each output RGB pixel was mapped to the nearest used RGB color in the original indexed BMP palette using squared Euclidean RGB distance. Ties resolve to the first/lowest original palette position. The original index raster was resized directly to the output canvas using nearest-neighbor and compared pixelwise with mapped output indices.

No geometric registration, crop detection, translation/scale optimization, or perspective correction was performed.

## Interpretation
Both output files use only colors exactly present in the original 43-color palette. The direct nearest-neighbor index-agreement values are baseline same-canvas comparisons, not registration scores. The aspect ratios differ from the original by about 5.8–6.7%; crop or aspect-ratio differences may affect direct agreement and do not by themselves prove design damage.

## Limitations
- This report covers the two output files attached in this audit turn only.
- The derived indexed BMPs are nearest-palette audit artifacts, not verified ground-truth knot maps.
- No training-pair approval, final dataset completion, model training, or generalization claim is made.
