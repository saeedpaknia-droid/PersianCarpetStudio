# Preliminary audit: carpet maps 1–3

Status: technical pre-audit only. This does not approve training pairs or demonstrate model training.

## Method
Each RGB output pixel was mapped to the nearest used RGB color in its original indexed BMP palette using squared Euclidean RGB distance. The original index image was also resized directly to the output canvas with nearest-neighbor and compared with mapped output indices. No geometric registration, crop detection, perspective correction, or motif alignment was performed. Thus direct-resize agreement is not a registration score.

## Results

| Project | Output dimensions | RGB colors | Exact original-palette membership | Direct-resize index agreement | Maximum RGB distance |
|---|---:|---:|---:|---:|---:|
| Golestani | 1000×1500 | 43 | 100.0000% | 71.0638% | 0 |
| Golestani | 1217×1610 | 43 | 100.0000% | 83.7996% | 0 |
| Golestani | 1610×2396 | 43 | 100.0000% | 92.4577% | 0 |
| Golestani | 600×900 | 43 | 100.0000% | 57.9467% | 0 |
| FourBag | 945×1417 | 56 | 95.0951% | 98.2706% | 1.7321 |
| Anahita | 1628×2171 | 73 | 91.3442% | 89.6958% | 3 |
| Anahita | 922×1302 | 66 | 88.7623% | 92.4814% | 3 |

## Interpretation

### Golestani
All four outputs use exactly the 43 RGB colors in the original palette. Direct-resize index agreement varies from 57.9467% to 92.4577%. The original aspect ratio is 2000/2800; all four output aspect ratios differ by about 5.83%–6.67%. This may indicate aspect-ratio change, crop, padding, or another resize behavior. The cause cannot be established without geometric registration.

### FourBag
The output has 56 RGB colors. 95.0951% of pixels exactly match an original palette color; maximum nearest-palette distance is sqrt(3). Direct-resize index agreement is 98.2706%.

### Anahita
The two outputs have 73 and 66 RGB colors. Exact original-palette membership is 91.3442% and 88.7623%; maximum nearest-palette distance is 3. Direct-resize index agreement is 89.6958% and 92.4814%.

## Input file hashes

| File | SHA-256 |
|---|---|
| golestani orginal.bmp | 4ab3a52582e257db922f323ae02ac06325915bb18c00457fba47c4fed96fab97 |
| TechnoFarsh...1000x1500...bmp | 1d241793f9be6e4a2e045c8e49d028dc3222dd3cc3e8be29026442875eafed20 |
| TechnoFarsh...1217x1610...bmp | e7efae2dcc7bef6b6f5b94b68ff766ec88112168397a19699a54ca0cd3707dd6 |
| TechnoFarsh...1610x2396...bmp | 2fcd4734df0234482cf2d6314b8cb26bdb148cbc22619fe22ff8ceb9ff077cd0 |
| TechnoFarsh...600x900...bmp | 069263e006cb224b6c43b35d5923ff3b0d19f3f17324d81402f24d0ca14966c9 |
| 4bagorginal.bmp | 745e441d281eb3813c89c741f5846c7440aced33fbae3d4900c8a462140995f5 |
| 4bag945.bmp | 5ed70b0e7bce7b1c09c021321e08ba1f9a3a87bf07ec6b74ea1995fa25937724 |
| 6anahitaorginal.bmp | ebac7c4839548ce5cab1f1057f3f71d3c2bbdc292272dfe506554ee2be8a5ba6 |
| 12anahita.bmp | f891bd4f5bdf45db79cbb7556ce6c8246710fc56beb0cedd145e5c92b24aee12 |
| 4anahita.bmp | 54bffceeb370cb58f8e96f8b4687caac63642747f21e604bae4996e3f3fa2c22 |

## Limitations and next work
Color membership and direct-resize index agreement do not measure geometric fidelity or motif-boundary quality. Next, inspect crop/padding and perform geometric registration separately. Keep every output with its original project in the same dataset split.
