"""Focused tests for the palette-index model; run in the ONNX model workflow."""
import unittest

import numpy as np
import torch

from training.palette_index_model import PaletteIndexRestorationNet, rgba_to_first_seen_indices


class PaletteIndexModelTests(unittest.TestCase):
    def test_rgba_palette_order_matches_desktop_first_seen_order(self):
        red = [255, 0, 0, 255]
        blue = [0, 0, 255, 255]
        green = [0, 255, 0, 255]
        rgba = np.asarray([[red, blue, red, green], [blue, green, red, blue]], dtype=np.uint8)
        indices, palette = rgba_to_first_seen_indices(rgba)
        np.testing.assert_array_equal(indices, np.asarray([[0, 1, 0, 2], [1, 2, 0, 1]], dtype=np.uint8))
        np.testing.assert_allclose(palette, np.asarray([red, blue, green], dtype=np.float32) / 255.0)

    def test_model_supports_dynamic_source_target_and_palette_shapes(self):
        torch.manual_seed(7)
        model = PaletteIndexRestorationNet(channels=16, residual_blocks=1).eval()
        with torch.no_grad():
            for source_h, source_w, target_h, target_w, palette_size in (
                (12, 15, 24, 30, 5), (17, 11, 25, 19, 9)
            ):
                indices = torch.randint(0, palette_size, (1, source_h, source_w), dtype=torch.long)
                palette = torch.rand((1, palette_size, 4), dtype=torch.float32)
                size = torch.tensor([[target_h, target_w]], dtype=torch.long)
                logits = model(indices, palette, size)
                self.assertEqual((1, target_h, target_w, palette_size), tuple(logits.shape))
                self.assertTrue(torch.isfinite(logits).all())
                prediction = logits.argmax(dim=-1)
                self.assertGreaterEqual(int(prediction.min()), 0)
                self.assertLess(int(prediction.max()), palette_size)

    def test_rejects_more_than_256_distinct_colors(self):
        rgba = np.zeros((1, 257, 4), dtype=np.uint8)
        for index in range(257):
            rgba[0, index] = [index % 256, index // 256, 1, 255]
        with self.assertRaises(ValueError):
            rgba_to_first_seen_indices(rgba)


if __name__ == "__main__":
    unittest.main()
