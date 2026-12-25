"""Focused tests for the palette-index model; run in the ONNX model workflow."""
import hashlib
import json
import tempfile
import unittest
from pathlib import Path

import numpy as np
import torch
from PIL import Image

from training.palette_index_model import PaletteIndexRestorationNet, rgba_to_first_seen_indices
from training.train_palette_index_model import (
    export_and_validate, load_original_maps, make_patch, split_by_project,
)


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

    def test_zeroed_learned_head_preserves_nearest_neighbor_indices(self):
        torch.manual_seed(11)
        model = PaletteIndexRestorationNet(channels=16, residual_blocks=1).eval()
        with torch.no_grad():
            model.feature_projection.weight.zero_()
            model.feature_projection.bias.zero_()
            for parameter in model.subpixel_decoder.parameters():
                parameter.zero_()
            indices = torch.tensor([[[0, 1, 2], [2, 1, 0]]], dtype=torch.long)
            palette = torch.rand((1, 3, 4), dtype=torch.float32)
            target_size = torch.tensor([[4, 5]], dtype=torch.long)
            logits = model(indices, palette, target_size)
            nearest = torch.nn.functional.interpolate(
                indices.to(torch.float32).unsqueeze(1),
                size=(4, 5), mode="nearest"
            ).squeeze(1).to(torch.long)
            self.assertTrue(torch.equal(logits.argmax(dim=-1), nearest))

    def test_subpixel_decoder_runs_at_target_resolution(self):
        torch.manual_seed(19)
        model = PaletteIndexRestorationNet(channels=16, residual_blocks=1).eval()
        observed = []
        handle = model.subpixel_decoder.register_forward_hook(
            lambda _module, _inputs, output: observed.append(tuple(output.shape))
        )
        with torch.no_grad():
            indices = torch.randint(0, 7, (1, 21, 17), dtype=torch.long)
            palette = torch.rand((1, 7, 4), dtype=torch.float32)
            target_size = torch.tensor([[41, 29]], dtype=torch.long)
            logits = model(indices, palette, target_size)
        handle.remove()
        self.assertEqual([(1, 16, 41, 29)], observed)
        self.assertEqual((1, 41, 29, 7), tuple(logits.shape))

    def test_onnx_export_matches_pytorch_for_dynamic_target_shapes(self):
        rng = np.random.default_rng(23)
        sample = {
            "design": "ONNX parity fixture",
            "indices": rng.integers(0, 4, size=(64, 64), dtype=np.uint8),
            "palette_rgba": rng.random((4, 4), dtype=np.float32),
            "paletteSize": 4,
        }
        model = PaletteIndexRestorationNet(channels=16, residual_blocks=1)
        with tempfile.TemporaryDirectory() as output:
            model_path, validation = export_and_validate(
                model, Path(output), sample, patch_size=32, seed=29
            )
            self.assertTrue(model_path.is_file())
            self.assertEqual("ONNX Runtime CPU", validation["runtime"])
            self.assertEqual(2, len(validation["dynamicShapeParityChecks"]))
            self.assertTrue(all(item["allIndicesWithinPalette"] for item in validation["dynamicShapeParityChecks"]))

    def test_project_split_has_disjoint_train_calibration_and_final_test_sets(self):
        projects = [{"design": f"Design-{index}"} for index in range(6)]
        training, calibration, final_test = split_by_project(projects)
        training_names = {item["design"] for item in training}
        calibration_names = {item["design"] for item in calibration}
        test_names = {item["design"] for item in final_test}
        self.assertEqual(4, len(training))
        self.assertEqual(1, len(calibration))
        self.assertEqual(1, len(final_test))
        self.assertFalse(training_names & calibration_names)
        self.assertFalse(training_names & test_names)
        self.assertFalse(calibration_names & test_names)

    def test_project_split_requires_three_distinct_projects(self):
        with self.assertRaises(ValueError):
            split_by_project([{"design": "A"}, {"design": "B"}])

    def test_load_original_maps_skips_only_explicitly_unavailable_payloads(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            entries = []
            for design in ("A", "B", "C"):
                image_path = root / f"{design}.bmp"
                image = Image.new("P", (16, 16))
                palette = [0] * 768
                palette[3:6] = [255, 255, 255]
                image.putpalette(palette)
                for y in range(16):
                    for x in range(16):
                        image.putpixel((x, y), (x + y) % 2)
                image.save(image_path)
                entries.append({
                    "design": design,
                    "role": "original",
                    "relativePath": image_path.name,
                    "sha256": hashlib.sha256(image_path.read_bytes()).hexdigest(),
                    "width": 16,
                    "height": 16,
                    "payloadStoredInRepository": True,
                })

            # This Moris payload was intentionally removed from the public repo.
            entries.append({
                "design": "Moris",
                "role": "original",
                "relativePath": "removed-moris.bmp",
                "sha256": "0" * 64,
                "width": 16,
                "height": 16,
                "payloadStoredInRepository": False,
            })
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({"files": entries}), encoding="utf-8")

            originals = load_original_maps(manifest_path, root)

            self.assertEqual(["A", "B", "C"], [item["design"] for item in originals])

    def test_load_original_maps_fails_when_manifest_claims_missing_payload_is_stored(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({
                "files": [{
                    "design": "Missing",
                    "role": "original",
                    "relativePath": "missing.bmp",
                    "sha256": "0" * 64,
                    "width": 16,
                    "height": 16,
                    "payloadStoredInRepository": True,
                }]
            }), encoding="utf-8")

            with self.assertRaises(FileNotFoundError):
                load_original_maps(manifest_path, root)

    def test_patch_degradation_uses_nearest_neighbor_and_preserves_index_values(self):
        indices = np.tile(np.asarray([0, 1, 2, 1], dtype=np.uint8), (128, 32))
        sample = {"design": "Synthetic", "indices": indices}
        source, target = make_patch(sample, 96, np.random.default_rng(42), augment=False)
        self.assertEqual((96, 96), target.shape)
        self.assertGreaterEqual(source.shape[0], 8)
        self.assertGreaterEqual(source.shape[1], 8)
        self.assertLessEqual(source.shape[0], 96)
        self.assertLessEqual(source.shape[1], 96)
        self.assertEqual({0, 1, 2}, set(np.unique(source).tolist()))
        self.assertEqual({0, 1, 2}, set(np.unique(target).tolist()))

    def test_rejects_more_than_256_distinct_colors(self):
        rgba = np.zeros((1, 257, 4), dtype=np.uint8)
        for index in range(257):
            rgba[0, index] = [index % 256, index // 256, 1, 255]
        with self.assertRaises(ValueError):
            rgba_to_first_seen_indices(rgba)


if __name__ == "__main__":
    unittest.main()
