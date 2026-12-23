import json
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from training.build_index_preserving_resize_candidates import sha256
from training.evaluate_index_resize_quality import evaluate_candidates


class IndexedResizeQualityTests(unittest.TestCase):
    def test_reports_area_components_and_transition_metrics_without_approval(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original = root / "original.bmp"
            derivative = root / "derivative.bmp"
            original_image = Image.new("P", (4, 4))
            original_image.putpalette([0, 0, 0, 255, 0, 0] + [0] * (768 - 6))
            original_image.putdata([
                0, 0, 1, 1,
                0, 0, 1, 1,
                0, 1, 1, 1,
                0, 0, 0, 1,
            ])
            original_image.save(original)
            Image.new("RGB", (2, 2), (0, 0, 0)).save(derivative)
            candidate_dir = root / "candidates"
            candidate_dir.mkdir()
            candidate = candidate_dir / "candidate.bmp"
            resized = original_image.resize((2, 2), Image.Resampling.NEAREST)
            resized.save(candidate)
            index = {
                "schemaVersion": 1,
                "records": [{
                    "design": "Sample",
                    "original": "original.bmp",
                    "originalSha256": sha256(original),
                    "output": "candidate.bmp",
                    "outputSha256": sha256(candidate),
                    "outputDimensions": [2, 2],
                }],
            }
            index_path = candidate_dir / "candidate-index.json"
            index_path.write_text(json.dumps(index), encoding="utf-8")
            output = candidate_dir / "quality-metrics.json"

            result = evaluate_candidates(index_path, root, output)

            self.assertEqual(1, result["pairCount"])
            record = result["records"][0]
            self.assertIn("0", record["source"]["colorAreaShare"])
            self.assertIn("1", record["candidate"]["connectedComponents4"])
            self.assertIn("horizontalTransitionRateDelta", record)
            self.assertIn("not-a-training-pair", record["approval"])
            self.assertEqual("diagnostic-only; no training pairs approved", result["status"])
            self.assertTrue(output.is_file())

    def test_rejects_candidate_hash_mismatch(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original = root / "original.bmp"
            Image.new("P", (2, 2)).save(original)
            candidate_dir = root / "candidates"
            candidate_dir.mkdir()
            candidate = candidate_dir / "candidate.bmp"
            Image.new("P", (2, 2)).save(candidate)
            index_path = candidate_dir / "candidate-index.json"
            index_path.write_text(json.dumps({
                "schemaVersion": 1,
                "records": [{
                    "design": "Sample", "original": "original.bmp",
                    "originalSha256": sha256(original), "output": "candidate.bmp",
                    "outputSha256": "incorrect", "outputDimensions": [2, 2],
                }],
            }), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "candidate SHA-256 mismatch"):
                evaluate_candidates(index_path, root, candidate_dir / "report.json")


if __name__ == "__main__":
    unittest.main()
