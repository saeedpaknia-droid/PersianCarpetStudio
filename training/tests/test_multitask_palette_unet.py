"""Shape, task-conditioning and palette-boundary tests for the multi-task U-Net."""
import unittest

import torch

from training.multitask_palette_unet import MultiTaskPaletteUNet


class MultiTaskPaletteUNetTests(unittest.TestCase):
    def setUp(self):
        torch.manual_seed(101)
        self.model = MultiTaskPaletteUNet(base_channels=16).eval()

    def test_upscale_task_returns_palette_logits_at_requested_size(self):
        indices = torch.randint(0, 7, (2, 17, 19), dtype=torch.long)
        palette = torch.rand(2, 7, 4)
        mask = torch.ones(2, 17, 19)
        size = torch.tensor([[41, 47]], dtype=torch.long)
        task = torch.zeros(2, dtype=torch.long)
        with torch.no_grad():
            logits = self.model(indices, palette, mask, size, task)
        self.assertEqual((2, 41, 47, 7), tuple(logits.shape))
        self.assertTrue(torch.isfinite(logits).all())
        self.assertLess(int(logits.argmax(-1).max()), 7)

    def test_inpainting_task_supports_missing_region_mask(self):
        indices = torch.randint(0, 9, (1, 32, 28), dtype=torch.long)
        palette = torch.rand(1, 9, 4)
        mask = torch.ones(1, 32, 28)
        mask[:, 8:24, 7:21] = 0
        size = torch.tensor([[32, 28]], dtype=torch.long)
        task = torch.ones(1, dtype=torch.long)
        with torch.no_grad():
            logits = self.model(indices, palette, mask, size, task)
        self.assertEqual((1, 32, 28, 9), tuple(logits.shape))
        self.assertTrue(torch.isfinite(logits).all())

    def test_shared_weights_are_used_for_both_task_modes(self):
        indices = torch.randint(0, 5, (1, 24, 24), dtype=torch.long)
        palette = torch.rand(1, 5, 4)
        mask = torch.ones(1, 24, 24)
        size = torch.tensor([[24, 24]], dtype=torch.long)
        with torch.no_grad():
            upscale = self.model(indices, palette, mask, size, torch.tensor([0]))
            inpaint = self.model(indices, palette, mask, size, torch.tensor([1]))
        self.assertEqual(upscale.shape, inpaint.shape)
        self.assertFalse(torch.allclose(upscale, inpaint))

    def test_rejects_too_small_or_misaligned_base_width(self):
        with self.assertRaises(ValueError):
            MultiTaskPaletteUNet(base_channels=12)


if __name__ == "__main__":
    unittest.main()
