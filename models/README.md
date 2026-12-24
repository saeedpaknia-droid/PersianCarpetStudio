# AI models

Optional ONNX model files belong in this directory. Model weights are not committed to Git; document their source, license, checksum, and expected input/output contract before adding a model to the application.

## Version 1 model manifest

A model must be accompanied by a JSON manifest (for example, `carpet-reconstruction.manifest.json`) beside the ONNX file. The application validator currently verifies:

- Manifest schema version `1` and task `paired-knot-map-reconstruction`.
- A single sibling `.onnx` filename (subdirectory paths are rejected), with symbolic links rejected when they resolve outside the manifest directory.
- SHA-256 checksum of the exact model file.
- Exact input/output tensor names, element types, and symbolic dimensions.

The supported v1 tensor contract is:

| Direction | Name | Type | Shape |
|---|---|---|---|
| Input | `palette_indices` | int64 | [1, source_height, source_width] |
| Input | `palette_rgba` | float32 | [1, palette_size, 4] |
| Input | `target_size` | int64 | [1, 2] |
| Output | `palette_logits` | float32 | [1, target_height, target_width, palette_size] |

The output represents one score per palette class for each target knot. The consuming application must select a palette index (for example, argmax) and validate every index against the supplied palette. It must never interpolate RGB pixels or apply blur to the discrete knot map.

Example manifest (replace the checksum with the actual model file's SHA-256):

```json
{
  "schemaVersion": 1,
  "task": "paired-knot-map-reconstruction",
  "modelFile": "carpet-reconstruction.onnx",
  "sha256": "REPLACE_WITH_64_HEX_CHARACTERS",
  "inputs": [
    { "name": "palette_indices", "type": "int64", "shape": ["1", "source_height", "source_width"] },
    { "name": "palette_rgba", "type": "float32", "shape": ["1", "palette_size", "4"] },
    { "name": "target_size", "type": "int64", "shape": ["1", "2"] }
  ],
  "outputs": [
    { "name": "palette_logits", "type": "float32", "shape": ["1", "target_height", "target_width", "palette_size"] }
  ]
}
```

**Important:** manifest validation is not sufficient by itself. The application now also validates ONNX graph metadata and runs CPU inference through `OnnxCarpetReconstructionService`. The desktop command requires the model manifest and verifies the ONNX SHA-256 before inference.


## Experimental model delivery

The workflow `.github/workflows/train-palette-index-model.yml` creates the
experimental package from the six SHA-256-verified indexed original maps.
The package is uploaded in GitHub Actions as
`experimental-carpet-reconstruction-onnx` and contains:

- `carpet-reconstruction.onnx`: trained model weights.
- `carpet-reconstruction.manifest.json`: v1 tensor contract and model SHA-256.
- `training-report.json`: project splits, training settings, independent
  synthetic final-test metrics, and ONNX Runtime parity checks.

Download and extract the artifact as one folder so the manifest and ONNX file
remain side by side. In the desktop app, set New width and New height, choose
**Experimental AI resize (ONNX)**, and select the extracted manifest file.
The current full-frame CPU inference engine enforces a safety ceiling of
**2,000,000 output knots and 40,000,000 palette logits per run**. Larger maps
must use a smaller target size in this model version; tiled inference is not
implemented yet. The limit is checked in the application engine itself, not
only in the desktop UI.

The application verifies the checksum and actual ONNX graph metadata, runs
CPU inference, and shows a three-way preview (original, nearest-neighbor, AI).
The active carpet is changed only after **Apply AI result**; **Cancel** leaves
the source document untouched. Palette order, RGBA colors, yarn profiles, and
stock history are retained. Region rectangles are scaled proportionally and
the preview warns that their semantic meaning still needs visual review.

## Latest experimental-model result (2026-12-23)

- GitHub Actions run:
  [51335665904](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51335665904).
- Artifact: `experimental-carpet-reconstruction-onnx`
  (artifact ID `17662794602`, 90-day retention).
- Training: 3,072 synthetic patches, 32 epochs, patch size 128; 4 projects
  for training, Heris held out for calibration, and Derakhti held out for the
  independent final test.
- Calibration: 78.0803% palette-index accuracy versus 78.0274% nearest-neighbor
  on 1,048,576 synthetic knots.
- Independent final test: 80.6146% versus 80.5785% nearest-neighbor on
  2,097,152 synthetic knots. This is a gain of 0.0361 percentage points
  (about 758 additional correct indices in this test set).
- The model uses a subpixel-aware target-space decoder and class-balanced
  training loss, while retaining a categorical nearest-neighbor prior.
- ONNX Runtime CPU and PyTorch parity passed for two dynamic source/target
  shapes; maximum absolute logit errors were below 0.000008.
- Model SHA-256:
  `ba006d56ffdb65acfd02627447ad8520c714cc3889d65be72b1c943ffa3e9d00`.

This remains an **experimental self-supervised baseline, not a production
model**. Targets were generated by synthetic nearest-neighbor downsampling of
indexed originals; no RGB derivative, human-approved source/target pair, or
human pair decision was used. The independent test is one held-out carpet
design under the same synthetic degradation process. The improvement over
nearest-neighbor is measurable but small and does not establish reliable
reconstruction of real user-provided carpets. A larger, diverse, visually
reviewed and correctly aligned paired dataset is still required for a
production-quality general model.
