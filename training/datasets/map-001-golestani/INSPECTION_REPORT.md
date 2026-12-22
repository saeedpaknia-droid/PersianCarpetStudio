# Map 001 — Golestani: source and TechnoFarsh output inspection
Inspection date: 2026-12-22
Status: PARTIAL — six output files inspected; original BMP bytes unavailable in this session.

## Scope and evidence
The six transformed BMP files listed below were present in the processing runtime and inspected directly with Pillow/NumPy. The original file named 'golestani orginal.bmp' was not present in the runtime and could not be retrieved from the conversation file index. Therefore its previously reported properties (2000 x 2800, BMP indexed/palette mode P, 43 used colors) are recorded as prior conversational metadata only, not as a fresh binary inspection.

The user explicitly confirmed that all six outputs belong to this same original map. Two different TechnoFarsh operation IDs are retained as metadata; they are not assumed to be the same processing job.

## Output file inspection

| # | Filename | Dimensions (W x H) | BMP mode | Distinct RGB colors | TechnoFarsh operation ID | SHA-256 |
|---|---|---:|---|---:|---|---|
| 1 | TechnoFarsh_Resize_1000269231_2000x2800_2400x3200_20261221_16-48-01.bmp | 2400 x 3200 | RGB | 43 | 1000269231 | 77b68e551118fb36a96be882ad7fe24b66024e90f2243db746b8d102a539085a |
| 2 | TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp | 2000 x 2000 | RGB | 43 | 1000269231 | c0854e6cbc1b334bbec9ae6fe9e717ee1345138c4ffc26757d10f311fb8f7a9c |
| 3 | TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp | 600 x 900 | RGB | 43 | 1000076320 | 069263e006cb224b6c43b35d5923ff3b0d19f3f17324d81402f24d0ca14966c9 |
| 4 | TechnoFarsh_Resize_1000076320_2000x2800_1610x2396_20261216_09-27-54.bmp | 1610 x 2396 | RGB | 43 | 1000076320 | 2fcd4734df0234482cf2d6314b8cb26bdb148cbc22619fe22ff8ceb9ff077cd0 |
| 5 | TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp | 1217 x 1610 | RGB | 43 | 1000076320 | e7efae2dcc7bef6b6f5b94b68ff766ec88112168397a19699a54ca0cd3707dd6 |
| 6 | TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp | 1000 x 1500 | RGB | 43 | 1000076320 | 1d241793f9be6e4a2e045c8e49d028dc3222dd3cc3e8be29026442875eafed20 |

## Verified findings across the six outputs
- All six are BMP files decoded as RGB, not indexed/palette mode.
- Every output contains exactly 43 distinct RGB triplets.
- The six sets of RGB triplets are exactly identical: intersection size 43 and symmetric difference 0 for every output against the first output.
- This establishes consistent color values across the six outputs. It does NOT establish that the original palette index ordering was preserved, because RGB BMP files do not carry the original indexed pixel plane.
- Pixel counts naturally differ with dimensions. Dominant RGB colors vary in rank/count by output; this is not by itself evidence of color remapping.
- The original-to-output geometric/pixel correspondence has not yet been validated because the original pixel plane is unavailable.

## Data integrity and training interpretation
- SHA-256 values above identify the exact six output files inspected. If files are re-uploaded in a later chat, compare their SHA-256 values before assuming they are byte-identical.
- The original map's reported 43-color indexed palette should be used as the canonical palette only after the actual original BMP is re-uploaded and inspected.
- Build an exact RGB-triplet -> original palette-index lookup. Require every output color to map to exactly one original palette entry. If any color is missing or ambiguous, do not silently approximate it; quarantine that pair for review.
- Convert each output pixel into the canonical palette-index plane only after the mapping is verified.
- Keep all six variants grouped under one source-map/project ID in dataset splitting. Do not put some variants of this same map in training and others in validation, as that would cause leakage.
- One source design with six transformations is useful for pipeline validation and a small overfit experiment, but it is insufficient to establish generalization to Persian carpet designs.

## What is and is not stored in Git
This report and the file identity metadata are stored in the repository. The six raw BMP binary payloads are NOT committed by this documentation change; their exact filenames, dimensions and SHA-256 fingerprints are recorded above. The original BMP binary is also not available to commit or inspect in this session.

## Next checkpoint
The next conversation should not ask the user to re-send the six transformed images if they still have their original copies and can be verified by SHA-256. It should request the original 'golestani orginal.bmp' because that file's bytes are missing, inspect it, and finish the source-to-output palette/index validation. Once Map 001 is complete, request Map 002 from the user.
