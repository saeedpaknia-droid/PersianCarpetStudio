import json
import tempfile
import unittest
from pathlib import Path

from training.audit_dataset import audit
from training.prepare_dataset import prepare


def make_map(indices, width=2, height=2):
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


def make_sample(project, target_indices=None):
    source = make_map([0, 1, 1, 0])
    target = make_map(
        target_indices if target_indices is not None else [0, 0, 1, 0],
    )
    return {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "projectName": project,
        "source": source,
        "target": target,
    }


class DatasetAuditTests(unittest.TestCase):
    def test_reports_splits_palette_usage_and_duplicate_pairs(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            prepared = root / "prepared"
            samples.mkdir()
            for filename, project in (("a.json", "project-a"), ("b.json", "project-b")):
                (samples / filename).write_text(
                    json.dumps(make_sample(project)), encoding="utf-8"
                )
            prepare(samples, prepared, validation_ratio=0.5)

            report = audit(samples, prepared / "dataset-index.json")

            self.assertEqual(2, report["sampleCount"])
            self.assertEqual(2, report["projectCount"])
            self.assertEqual(1, report["splits"]["train"]["samples"])
            self.assertEqual(1, report["splits"]["validation"]["samples"])
            self.assertEqual(1, len(report["duplicatePairs"]))
            self.assertEqual(16, report["paletteIndexUsage"]["0"] + report["paletteIndexUsage"]["1"])
            self.assertTrue(any("duplicate" in warning for warning in report["warnings"]))

    def test_flags_unchanged_source_target_pairs(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            prepared = root / "prepared"
            samples.mkdir()
            for filename, project in (("a.json", "project-a"), ("b.json", "project-b")):
                (samples / filename).write_text(
                    json.dumps(make_sample(project, [0, 1, 1, 0])), encoding="utf-8"
                )
            prepare(samples, prepared, validation_ratio=0.5)

            report = audit(samples, prepared / "dataset-index.json")

            self.assertEqual(["a.json", "b.json"], report["unchangedPairs"])
            self.assertTrue(any("identical source and target" in warning for warning in report["warnings"]))

    def test_rejects_unsafe_index_filename(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            samples = root / "samples"
            samples.mkdir()
            index = root / "index.json"
            index.write_text(json.dumps({
                "schemaVersion": 1,
                "task": "paired-knot-map-reconstruction",
                "samples": [{"file": "../escape.json", "split": "train"}],
            }), encoding="utf-8")
            with self.assertRaises(ValueError):
                audit(samples, index)


if __name__ == "__main__":
    unittest.main()
