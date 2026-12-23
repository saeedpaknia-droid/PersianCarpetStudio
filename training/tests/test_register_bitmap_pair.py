"""Regression tests for indexed bitmap registration helpers."""
import unittest
import numpy as np
from training.register_bitmap_pair import (
    map_to_palette, diagnostic_images, dimension_scale_homography
)

class DimensionScaleHomographyTests(unittest.TestCase):
    def test_uses_center_aligned_pixel_coordinate_scale(self):
        transform = dimension_scale_homography((900, 600), (2800, 2000))
        sx = 2000 / 600
        sy = 2800 / 900
        expected = np.array([
            [sx, 0.0, (sx - 1.0) / 2.0],
            [0.0, sy, (sy - 1.0) / 2.0],
            [0.0, 0.0, 1.0],
        ])
        np.testing.assert_allclose(transform, expected)

    def test_rejects_non_positive_dimensions(self):
        with self.assertRaises(ValueError):
            dimension_scale_homography((0, 600), (2800, 2000))


class DiagnosticImageTests(unittest.TestCase):
    def test_diagnostics_distinguish_match_mismatch_and_outside_overlap(self):
        original_rgb = np.zeros((1, 3, 3), dtype=np.uint8)
        original_idx = np.array([[1, 2, 1]], dtype=np.uint8)
        warped_idx = np.array([[1, 1, 2]], dtype=np.uint8)
        overlap = np.array([[True, True, False]])
        used = np.array([1, 2], dtype=np.uint8)
        colors = np.array([[10, 20, 30], [40, 50, 60]], dtype=np.int16)
        overlay, mask, diff = diagnostic_images(
            original_rgb, original_idx, warped_idx, overlap, used, colors)
        np.testing.assert_array_equal(mask, np.array([[255, 255, 0]], dtype=np.uint8))
        np.testing.assert_array_equal(diff[0, 0], np.array([0, 160, 0], dtype=np.uint8))
        np.testing.assert_array_equal(diff[0, 1], np.array([220, 32, 32], dtype=np.uint8))
        np.testing.assert_array_equal(diff[0, 2], np.array([32, 32, 32], dtype=np.uint8))
        self.assertEqual(overlay.shape, original_rgb.shape)


class PaletteDistanceRegressionTest(unittest.TestCase):
    def test_extreme_rgb_distances_do_not_overflow(self):
        used = np.array([3, 7, 11, 19], dtype=np.uint8)
        colors = np.array([[0,0,0],[255,255,255],[255,0,255],[0,255,0]], dtype=np.int16)
        rgb = np.array([[[0,0,0],[255,255,255],[255,0,255],[0,255,0],[254,254,254]]], dtype=np.uint8)
        mapped = map_to_palette(rgb, used, colors)
        np.testing.assert_array_equal(mapped, np.array([[3,7,11,19,7]], dtype=np.uint8))

    def test_ties_choose_first_used_palette_index(self):
        used = np.array([5,9], dtype=np.uint8)
        colors = np.array([[0,0,0],[2,0,0]], dtype=np.int16)
        rgb = np.array([[[1,0,0]]], dtype=np.uint8)
        mapped = map_to_palette(rgb, used, colors)
        self.assertEqual(int(mapped[0,0]), 5)

    def test_unique_color_mapping_matches_per_pixel_reference(self):
        rng = np.random.default_rng(20261224)
        used = np.array([2, 5, 9, 17], dtype=np.uint8)
        colors = np.asarray(
            [[0, 0, 0], [255, 255, 255], [240, 32, 16], [20, 200, 80]],
            dtype=np.int16,
        )
        choices = np.asarray(
            [[0, 0, 0], [255, 255, 255], [125, 120, 115], [240, 32, 16],
             [20, 200, 80], [64, 64, 64]], dtype=np.uint8,
        )
        rgb = choices[rng.integers(0, len(choices), size=(23, 31))]
        expected = np.empty(rgb.shape[:2], dtype=np.uint8)
        colors32 = colors.astype(np.int32)
        for y in range(rgb.shape[0]):
            for x in range(rgb.shape[1]):
                distances = np.sum(
                    (colors32 - rgb[y, x].astype(np.int32)) ** 2,
                    axis=1,
                )
                expected[y, x] = used[int(np.argmin(distances))]
        np.testing.assert_array_equal(map_to_palette(rgb, used, colors), expected)

if __name__ == "__main__":
    unittest.main()
