# AI models

Optional ONNX model files belong in this directory. Model weights are not committed to Git; document their source, license, checksum, and expected input/output contract before adding a model to the application.

## Version 1 model manifest

A model must be accompanied by a JSON manifest (for example, `carpet-reconstruction.manifest.json`) beside the ONNX file. The application validator currently verifies:

- Manifest schema version `1` and task `paired-knot-map-reconstruction`.
- A relative `.onnx` model path that stays inside the manifest directory.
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

The workflow `.github/workflows/train-palette-index-model.yml` creates the experimental package from the six verified indexed original maps. The package is uploaded in GitHub Actions as `experimental-carpet-reconstruction-onnx` and contains:

- `carpet-reconstruction.onnx`: trained model weights.
- `carpet-reconstruction.manifest.json`: v1 tensor contract and SHA-256.
- `training-report.json`: project split, training settings, held-out synthetic validation metrics, and ONNX Runtime parity checks.

Download and extract the artifact as one folder so the manifest and ONNX file remain side by side. In the desktop app, set New width and New height, choose **Experimental AI resize (ONNX)**, and select the extracted manifest file. The application validates the checksum and actual graph metadata before CPU inference.

This model is an experimental self-supervised baseline trained on 480 synthetic patches from five of the six indexed original designs; one whole design was held out. It does not use RGB derivatives or human-approved paired examples. In the latest calibrated run (GitHub Actions run `51329580027`), index accuracy was 88.9151% versus 88.9138% for nearest-neighbor on 221,184 synthetic held-out pixels. The calibration strength was selected on this same held-out validation set; the difference is only about three pixels and is not evidence of a meaningful gain or real-world generalization. The ONNX model passed graph checks, dynamic-shape ONNX Runtime CPU parity checks, and was uploaded as an Actions artifact, but it is not production-approved. Build a broader, independently held-out set of visually reviewed pairs before claiming reconstruction quality.
