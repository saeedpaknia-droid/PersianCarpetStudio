import importlib.util
import unittest

if importlib.util.find_spec("torch") is None:
    TORCH_AVAILABLE = False
else:
    TORCH_AVAILABLE = True
    import torch
    from training.model import CarpetReconstructionNet


@unittest.skipUnless(TORCH_AVAILABLE, "PyTorch is installed through training/requirements.txt")
class CarpetReconstructionModelTests(unittest.TestCase):
    def test_forward_supports_different_palette_and_target_sizes(self):
        model = CarpetReconstructionNet(hidden_channels=8, residual_blocks=1)
        for source_height, source_width, palette_size, target_height, target_width in (
            (5, 7, 3, 9, 11),
            (4, 6, 5, 3, 8),
        ):
            indices = torch.randint(0, palette_size, (1, source_height, source_width))
            palette = torch.rand(1, palette_size, 4)
            target_size = torch.tensor([[target_height, target_width]])
            logits = model(indices, palette, target_size)
            self.assertEqual(
                (1, target_height, target_width, palette_size), tuple(logits.shape)
            )
            self.assertTrue(torch.isfinite(logits).all().item())

    def test_forward_supports_training_gradients(self):
        model = CarpetReconstructionNet(hidden_channels=8, residual_blocks=1)
        indices = torch.tensor([[[0, 1], [1, 0]]], dtype=torch.long)
        palette = torch.rand(1, 2, 4)
        target_size = torch.tensor([[3, 4]], dtype=torch.long)
        target = torch.randint(0, 2, (1, 3, 4))
        logits = model(indices, palette, target_size)
        loss = torch.nn.functional.cross_entropy(logits.permute(0, 3, 1, 2), target)
        loss.backward()
        self.assertTrue(any(parameter.grad is not None for parameter in model.parameters()))


if __name__ == "__main__":
    unittest.main()
