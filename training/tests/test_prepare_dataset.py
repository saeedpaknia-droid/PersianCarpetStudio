import json
import tempfile
import unittest
from pathlib import Path

from training.prepare_dataset import DatasetError, prepare, validate_sample


def make_map(indices, width=2, height=1):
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


def make_sample(project, source=None, target=None):
    return {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "projectName": project,
        "source": source or make_map([0, 1]),
        "target": target or make_map([1, 1]),
    }


class DatasetPreparationTests(unittest.TestCase):
    def test_validates_sample_and_keeps_projects_together(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            output = root / "prepared"
            samples.mkdir()
            (samples / "a.json").write_text(json.dumps(make_sample("project-a")), encoding="utf-8")
            (samples / "b.json").write_text(json.dumps(make_sample("project-a")), encoding="utf-8")
            (samples / "c.json").write_text(json.dumps(make_sample("project-b")), encoding="utf-8")

            result = prepare(samples, output, 0.34)

            self.assertEqual(3, result["sampleCount"])
            self.assertEqual(2, result["projectCount"])
            self.assertEqual(1, result["validationCount"])
            self.assertEqual(2, result["trainCount"])
            project_a_splits = {
                item["split"] for item in result["samples"]
                if item["projectName"] == "project-a"
            }
            self.assertEqual(1, len(project_a_splits))
            self.assertTrue((output / "dataset-index.json").exists())

    def test_rejects_palette_order_mismatch(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad.json"
            source = make_map([0, 1])
            target = make_map([1, 0])
            target["palette"] = list(reversed(target["palette"]))
            path.write_text(json.dumps(make_sample("project-a", source, target)), encoding="utf-8")
            with self.assertRaises(DatasetError):
                validate_sample(path)

    def test_rejects_palette_index_out_of_range(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad.json"
            path.write_text(
                json.dumps(make_sample("project-a", source=make_map([0, 4]))),
                encoding="utf-8")
            with self.assertRaises(DatasetError):
                validate_sample(path)


if __name__ == "__main__":
    unittest.main()
