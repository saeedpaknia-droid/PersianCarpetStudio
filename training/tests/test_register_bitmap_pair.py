"""Regression tests for indexed bitmap registration helpers."""
import unittest
import numpy as np
from training.register_bitmap_pair import map_to_palette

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

if __name__ == "__main__":
    unittest.main()
