import json
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image

from training.audit_bitmap_pair import audit


class BitmapPairAuditTests(unittest.TestCase):
    def test_audit_preserves_lowest_index_tie_break_and_writes_indexed_map(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original_path = root / "original.bmp"
            output_path = root / "output.bmp"
            mapped_path = root / "mapped.bmp"

            original = Image.new("P", (2, 2))
            palette = [0] * 768
            palette[0:3] = [0, 0, 0]
            palette[9:12] = [200, 0, 0]
            original.putpalette(palette)
            original.putdata([0, 3, 3, 0])
            original.save(original_path, format="BMP")

            output = Image.new("RGB", (2, 2))
            output.putdata([(0, 0, 0), (200, 0, 0), (100, 0, 0), (200, 0, 0)])
            output.save(output_path, format="BMP")

            report = audit(original_path, output_path, mapped_path)
            metrics = report["metrics"]

            self.assertEqual("lowest original palette index", report["method"]["tieBreak"])
            self.assertEqual(4, metrics["totalPixels"])
            self.assertEqual(3, metrics["exactOriginalPalettePixels"])
            self.assertEqual(75.0, metrics["exactOriginalPalettePercent"])
            self.assertEqual({"0": 3, "10000": 1}, metrics["nearestPaletteDistanceSquaredHistogram"])
            self.assertEqual(100.0, metrics["maxNearestPaletteRgbEuclideanDistance"])
            self.assertEqual(25.0, metrics["meanNearestPaletteRgbEuclideanDistance"])
            self.assertEqual(2, metrics["nearestNeighborIndexAgreementPixels"])
            self.assertEqual(50.0, metrics["nearestNeighborIndexAgreementPercent"])
            self.assertTrue(metrics["allOriginalUsedIndicesPresentInMappedOutput"])
            self.assertEqual(3, report["output"]["distinctRgbColors"])

            with Image.open(mapped_path) as mapped:
                self.assertEqual("P", mapped.mode)
                self.assertEqual([0, 3, 0, 3], np.asarray(mapped, dtype=np.uint8).reshape(-1).tolist())
                self.assertEqual(palette, mapped.getpalette())

    def test_audit_rejects_non_indexed_original(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            original_path = root / "original.bmp"
            output_path = root / "output.bmp"
            Image.new("RGB", (2, 2)).save(original_path, format="BMP")
            Image.new("RGB", (2, 2)).save(output_path, format="BMP")
            with self.assertRaisesRegex(ValueError, "indexed mode P"):
                audit(original_path, output_path)


if __name__ == "__main__":
    unittest.main()
