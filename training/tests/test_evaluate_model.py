import json
import tempfile
import unittest
from pathlib import Path

try:
    import torch
except ImportError:
    torch = None

from training.prepare_dataset import prepare

if torch is not None:
    from training.evaluate_model import _score, evaluate
    from training.train_model import train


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


def make_sample(project, target):
    return {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "projectName": project,
        "source": make_map([0, 1, 1, 0], 2, 2),
        "target": make_map(target, 2, 2),
    }


@unittest.skipIf(torch is None, "PyTorch is installed in the dedicated ONNX smoke-test job")
class ModelEvaluationTests(unittest.TestCase):
    def test_score_reports_exact_map_and_per_palette_recall(self):
        target = torch.tensor([[[0, 1], [1, 0]]], dtype=torch.long)
        predicted = torch.tensor([[[0, 0], [1, 0]]], dtype=torch.long)
        result = _score(target, predicted)
        self.assertEqual(4, result["totalKnots"])
        self.assertEqual(3, result["correctKnots"])
        self.assertFalse(result["exactMapMatch"])
        self.assertEqual(0.5, result["perPaletteIndex"]["1"]["recall"])

    def test_evaluation_reports_model_and_nearest_neighbor_baseline(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            prepared = root / "prepared"
            output = root / "output"
            samples.mkdir()
            for filename, project, target in (
                ("a.json", "project-a", [0, 1, 1, 0]),
                ("b.json", "project-b", [0, 0, 1, 0]),
            ):
                (samples / filename).write_text(
                    json.dumps(make_sample(project, target)), encoding="utf-8"
                )
            prepare(samples, prepared, validation_ratio=0.5)
            checkpoint = output / "model.pt"
            train(
                __import__("argparse").Namespace(
                    input_dir=samples,
                    index_path=prepared / "dataset-index.json",
                    epochs=1,
                    learning_rate=0.001,
                    device="cpu",
                    seed=1729,
                    hidden_channels=8,
                    residual_blocks=1,
                    checkpoint=checkpoint,
                    onnx_output=output / "model.onnx",
                )
            )
            report = evaluate(
                checkpoint, samples, prepared / "dataset-index.json", "validation", "cpu"
            )
            self.assertEqual(1, report["sampleCount"])
            self.assertIn("modelExactKnotAccuracy", report["summary"])
            self.assertIn("nearestNeighborExactKnotAccuracy", report["summary"])
            self.assertEqual(1, len(report["projects"]))
            self.assertTrue(report["samples"][0]["file"].endswith(".json"))


if __name__ == "__main__":
    unittest.main()
