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
            self.assertEqual(3, result["trainCount"] + result["validationCount"])
            project_splits = {}
            for item in result["samples"]:
                project_splits.setdefault(item["projectName"], set()).add(item["split"])
            self.assertEqual({"project-a", "project-b"}, set(project_splits))
            self.assertTrue(all(len(splits) == 1 for splits in project_splits.values()))
            self.assertEqual({"train", "validation"}, {next(iter(splits)) for splits in project_splits.values()})
            self.assertEqual(
                result["trainCount"],
                sum(item["split"] == "train" for item in result["samples"]),
            )
            self.assertEqual(
                result["validationCount"],
                sum(item["split"] == "validation" for item in result["samples"]),
            )
            self.assertTrue((output / "dataset-index.json").exists())
            for item in result["samples"]:
                source_bytes = (samples / item["file"]).read_bytes()
                import hashlib
                self.assertEqual(hashlib.sha256(source_bytes).hexdigest(), item["sha256"])

    def test_rejects_boolean_schema_version(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "bad.json"
            sample = make_sample("project-a")
            sample["schemaVersion"] = True
            path.write_text(json.dumps(sample), encoding="utf-8")
            with self.assertRaises(DatasetError):
                validate_sample(path)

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

    def test_single_project_never_creates_a_validation_leak(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            samples.mkdir()
            for name in ("a.json", "b.json"):
                (samples / name).write_text(
                    json.dumps(make_sample("same-carpet-project")),
                    encoding="utf-8",
                )

            result = prepare(samples, root / "prepared", 0.2)

            self.assertEqual(2, result["trainCount"])
            self.assertEqual(0, result["validationCount"])
            self.assertIn("at least two distinct projects", result["warning"])
            self.assertEqual({"train"}, {item["split"] for item in result["samples"]})

    def test_rejects_invalid_validation_ratios(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            samples.mkdir()
            (samples / "a.json").write_text(
                json.dumps(make_sample("project-a")), encoding="utf-8"
            )
            for ratio in (-0.01, 1.0, float("nan"), float("inf")):
                with self.subTest(ratio=ratio):
                    with self.assertRaises(DatasetError):
                        prepare(samples, root / "prepared", ratio)


if __name__ == "__main__":
    unittest.main()
