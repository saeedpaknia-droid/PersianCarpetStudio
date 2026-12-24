import hashlib
import json
import tempfile
import unittest
from pathlib import Path
from argparse import Namespace

from training.prepare_dataset import prepare

try:
    import torch
except ImportError:
    torch = None

if torch is not None:
    from training.train_model import train
else:
    train = None


def make_map(indices, width, height):
    return {
        "width": width,
        "height": height,
        "paletteIndices": indices,
        "palette": [
            {"red": 0, "green": 0, "blue": 0, "alpha": 255},
            {"red": 255, "green": 255, "blue": 255, "alpha": 255},
        ],
        "horizontalDensity": 7.0,
        "verticalDensity": 8.0,
        "regions": [],
    }


def make_sample(project):
    return {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "projectName": project,
        "source": make_map([0, 1, 1, 0], 2, 2),
        "target": make_map([0, 0, 1, 0, 1, 1, 1, 0, 0], 3, 3),
    }


@unittest.skipIf(torch is None, "PyTorch is installed in the dedicated ONNX smoke-test job")
class OnnxTrainingSmokeTests(unittest.TestCase):
    def test_training_exports_verified_dynamic_onnx_package(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            prepared = root / "prepared"
            output = root / "output"
            samples.mkdir()
            for filename, project in (("a.json", "project-a"), ("b.json", "project-b")):
                (samples / filename).write_text(
                    json.dumps(make_sample(project)), encoding="utf-8"
                )

            prepare(samples, prepared, validation_ratio=0.5)
            checkpoint = output / "carpet-model.pt"
            onnx_path = output / "carpet-reconstruction.onnx"
            result = train(Namespace(
                input_dir=samples,
                index_path=prepared / "dataset-index.json",
                epochs=1,
                learning_rate=0.001,
                device="cpu",
                seed=1729,
                hidden_channels=8,
                residual_blocks=1,
                checkpoint=checkpoint,
                onnx_output=onnx_path,
            ))

            manifest_path = onnx_path.with_suffix(".manifest.json")
            self.assertTrue(checkpoint.is_file())
            self.assertTrue(onnx_path.is_file())
            self.assertTrue(manifest_path.is_file())
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
            self.assertEqual("carpet-reconstruction.onnx", manifest["modelFile"])
            self.assertEqual(
                hashlib.sha256(onnx_path.read_bytes()).hexdigest().upper(),
                manifest["sha256"],
            )
            self.assertEqual(1, result["trainingSamples"])
            self.assertEqual(1, result["validationSamples"])


if __name__ == "__main__":
    unittest.main()
