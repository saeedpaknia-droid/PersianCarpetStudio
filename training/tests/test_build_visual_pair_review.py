import json
import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path

import numpy as np
from PIL import Image

from training.build_visual_pair_review import build_review


class VisualPairReviewTests(unittest.TestCase):
    def test_builds_diagnostic_preview_without_approving_pair(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original_dir = root / "data" / "raw" / "Sample"
            original_dir.mkdir(parents=True)
            original_path = original_dir / "original.bmp"
            derivative_path = original_dir / "derivative.bmp"

            original = Image.new("P", (8, 8))
            palette = [0, 0, 0, 255, 255, 255] + [0] * (768 - 6)
            original.putpalette(palette)
            original.putdata([0, 1] * 32)
            original.save(original_path, format="BMP")
            derivative = Image.new("RGB", (8, 8))
            derivative.putdata([(0, 0, 0), (255, 255, 255)] * 32)
            derivative.save(derivative_path, format="BMP")

            manifest = {
                "files": [
                    {"design": "Sample", "role": "original",
                     "relativePath": "data/raw/Sample/original.bmp"},
                    {"design": "Sample", "role": "derivative",
                     "fileName": "derivative.bmp",
                     "relativePath": "data/raw/Sample/derivative.bmp"},
                ]
            }
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
            output = root / "review"

            result = build_review(manifest_path, root, output)

            self.assertEqual(1, result["pairCount"])
            self.assertEqual("diagnostic-only; no pair approved", result["status"])
            self.assertEqual("pending-human-visual-review", result["records"][0]["approval"])
            record = result["records"][0]
            self.assertTrue((output / record["preview"]).is_file())
            self.assertTrue((output / record["originalIndexedCopy"]).is_file())
            self.assertTrue((output / record["overlayImage"]).is_file())
            self.assertTrue((output / record["overlapMask"]).is_file())
            self.assertTrue((output / record["differenceImage"]).is_file())

            with Image.open(output / record["originalIndexedCopy"]) as copied:
                self.assertEqual("P", copied.mode)
                self.assertEqual(original_path.read_bytes(), (output / record["originalIndexedCopy"]).read_bytes())
            with Image.open(output / record["nearestPaletteMappedIndexed"]) as mapped:
                self.assertEqual("P", mapped.mode)
                self.assertEqual(np.asarray(original, dtype=np.uint8).reshape(-1).tolist(), np.asarray(mapped, dtype=np.uint8).reshape(-1).tolist())
            with Image.open(output / record["registeredIndexed"]) as registered:
                self.assertEqual("P", registered.mode)
                self.assertEqual(np.asarray(original, dtype=np.uint8).reshape(-1).tolist(), np.asarray(registered, dtype=np.uint8).reshape(-1).tolist())
            self.assertTrue((output / "review-index.json").is_file())
            record_path = output / Path(record["preview"]).with_name(
                Path(record["preview"]).stem.replace("-review", "-record") + ".json"
            )
            self.assertTrue(record_path.is_file())

            # A second invocation must reuse the completed pair rather than
            # repeating palette mapping and regenerating all large bitmaps.
            with patch(
                "training.build_visual_pair_review.map_to_palette",
                side_effect=AssertionError("completed pair should be reused"),
            ):
                resumed = build_review(manifest_path, root, output)
            self.assertEqual(1, resumed["pairCount"])
            self.assertEqual(0, resumed["remainingPairs"])
            self.assertEqual(
                result["records"][0]["overlapIndexAgreementPercent"],
                resumed["records"][0]["overlapIndexAgreementPercent"],
            )


    def test_excludes_all_user_removed_derivatives(self):
        excluded_paths = [
                  "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp",
                  "data/raw/Golestani/TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp",
                  "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp",
                  "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp",
                  "data/raw/Hamedan/3hamedan.bmp"
        ]
        for relative_path in excluded_paths:
            with self.subTest(relative_path=relative_path):
                with tempfile.TemporaryDirectory() as temporary:
                    root = Path(temporary)
                    manifest_path = root / "manifest.json"
                    manifest_path.write_text(json.dumps({"files": [{
                        "design": "Excluded", "role": "derivative",
                        "fileName": Path(relative_path).name,
                        "relativePath": relative_path,
                        "width": 10, "height": 10, "sha256": "unused",
                    }]}), encoding="utf-8")
                    result = build_review(manifest_path, root, root / "review")
                    self.assertEqual(0, result["pairCount"])
                    self.assertEqual([], result["records"])

    def test_rejects_duplicate_original_for_design(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({
                "files": [
                    {"design": "Sample", "role": "original", "relativePath": "a.bmp"},
                    {"design": "Sample", "role": "original", "relativePath": "b.bmp"},
                ]
            }), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Duplicate original"):
                build_review(manifest_path, root, root / "review")

    def test_rejects_unknown_manifest_role(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({
                "files": [{"design": "Sample", "role": "preview"}]
            }), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Unsupported raw asset role"):
                build_review(manifest_path, root, root / "review")


if __name__ == "__main__":
    unittest.main()
