import json
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image

from training.build_index_preserving_resize_candidates import build_candidates, sha256


class IndexPreservingResizeCandidateTests(unittest.TestCase):
    def test_resizes_indices_with_nearest_neighbor_and_preserves_palette(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original_path = root / "original.bmp"
            derivative_path = root / "derivative.bmp"
            original = Image.new("P", (2, 2))
            palette = [0, 0, 0, 255, 0, 0] + [0] * (768 - 6)
            original.putpalette(palette)
            original.putdata([0, 1, 1, 0])
            original.save(original_path, format="BMP")
            Image.new("RGB", (4, 4), (255, 0, 0)).save(derivative_path, format="BMP")
            manifest = {
                "files": [
                    {"design": "Sample", "role": "original", "fileName": "original.bmp",
                     "relativePath": "original.bmp", "width": 2, "height": 2,
                     "sha256": sha256(original_path)},
                    {"design": "Sample", "role": "derivative", "fileName": "derivative.bmp",
                     "relativePath": "derivative.bmp", "width": 4, "height": 4,
                     "sha256": sha256(derivative_path)},
                ]
            }
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
            output = root / "candidates"

            result = build_candidates(manifest_path, root, output)

            self.assertEqual(1, result["pairCount"])
            self.assertIn("not-a-training-pair", result["records"][0]["approval"])
            generated = output / result["records"][0]["output"]
            with Image.open(generated) as image:
                self.assertEqual("P", image.mode)
                self.assertEqual((4, 4), image.size)
                self.assertEqual([0, 0, 1, 1, 0, 0, 1, 1,
                                  1, 1, 0, 0, 1, 1, 0, 0], np.asarray(image, dtype=np.uint8).reshape(-1).tolist())
                self.assertEqual(original.getpalette(), image.getpalette())
            self.assertTrue((output / "candidate-index.json").is_file())
            self.assertEqual(original_path.read_bytes(), (root / "original.bmp").read_bytes())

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
                    result = build_candidates(manifest_path, root, root / "out")
                    self.assertEqual(0, result["pairCount"])
                    self.assertEqual([], result["records"])

    def test_refuses_raw_payload_hash_mismatch(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original_path = root / "original.bmp"
            derivative_path = root / "derivative.bmp"
            Image.new("P", (2, 2)).save(original_path, format="BMP")
            Image.new("RGB", (2, 2)).save(derivative_path, format="BMP")
            manifest = {"files": [
                {"design": "Sample", "role": "original", "fileName": "original.bmp",
                 "relativePath": "original.bmp", "width": 2, "height": 2, "sha256": "bad"},
                {"design": "Sample", "role": "derivative", "fileName": "derivative.bmp",
                 "relativePath": "derivative.bmp", "width": 2, "height": 2,
                 "sha256": sha256(derivative_path)},
            ]}
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "SHA-256 mismatch"):
                build_candidates(manifest_path, root, root / "out")


if __name__ == "__main__":
    unittest.main()
