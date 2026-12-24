"""Synthetic corruption tests for the multi-task training data generators."""
import unittest

import numpy as np
import torch

from training.train_multitask_palette_unet import (
    make_inpaint_sample, make_upscale_sample, weighted_palette_loss,
)


class MultiTaskDataTests(unittest.TestCase):
    def setUp(self):
        self.indices = np.tile(np.arange(16, dtype=np.uint8), (128, 8))

    def test_upscale_sample_preserves_target_and_palette_ids(self):
        source, mask, target = make_upscale_sample(self.indices, 64, np.random.default_rng(4))
        self.assertEqual((64, 64), target.shape)
        self.assertEqual(1.0, float(mask.min()))
        self.assertLessEqual(source.shape[0], 64)
        self.assertLessEqual(source.shape[1], 64)
        self.assertTrue(set(np.unique(source)).issubset(set(np.unique(target))))

    def test_inpainting_loss_ignores_observed_pixels(self):
        logits = torch.randn(1, 4, 4, 3, requires_grad=True)
        target = torch.randint(0, 3, (1, 4, 4))
        missing = torch.zeros(1, 4, 4, dtype=torch.bool)
        missing[:, 1:3, 1:3] = True
        loss = weighted_palette_loss(logits, target, missing)
        loss.backward()
        self.assertTrue(torch.isfinite(loss))
        self.assertEqual(0.0, float(logits.grad[~missing].abs().sum()))
        self.assertGreater(float(logits.grad[missing].abs().sum()), 0.0)

    def test_inpaint_sample_hides_labels_and_returns_binary_mask(self):
        source, mask, target = make_inpaint_sample(self.indices, 64, np.random.default_rng(9))
        self.assertEqual((64, 64), source.shape)
        self.assertEqual((64, 64), target.shape)
        self.assertTrue(set(np.unique(mask)).issubset({0.0, 1.0}))
        self.assertGreater(int(np.count_nonzero(mask == 0)), 0)
        self.assertTrue(np.all(source[mask == 0] == 0))
        self.assertTrue(np.array_equal(source[mask == 1], target[mask == 1]))


if __name__ == "__main__":
    unittest.main()
