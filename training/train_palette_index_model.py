#!/usr/bin/env python3
"""Train/export an experimental ONNX model from verified indexed originals only.

Each synthetic input is a nearest-neighbor downsample of an indexed original patch;
the full-resolution original patch is the target. RGB derivatives and unreviewed
source/target pairs are never used as labels.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import random
from pathlib import Path
from typing import Any

import numpy as np
import onnx
import onnxruntime as ort
import torch
from PIL import Image
from torch.nn import functional as F

from training.palette_index_model import PaletteIndexRestorationNet, rgba_to_first_seen_indices


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def load_original_maps(manifest_path: Path, repository_root: Path) -> list[dict[str, Any]]:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    entries = manifest.get("files") if isinstance(manifest, dict) else None
    if not isinstance(entries, list):
        raise ValueError("manifest.files must be an array")
    originals: list[dict[str, Any]] = []
    designs: set[str] = set()
    for entry in entries:
        if not isinstance(entry, dict) or entry.get("role") != "original":
            continue
        design = entry.get("design")
        if not isinstance(design, str) or not design.strip():
            raise ValueError("every original must have a non-empty design name")
        if design in designs:
            raise ValueError(f"duplicate original map for design {design}")
        designs.add(design)
        relative_path = entry.get("relativePath")
        if not isinstance(relative_path, str) or not relative_path:
            raise ValueError(f"missing relativePath for {design}")
        path = repository_root / relative_path
        if not path.is_file():
            raise FileNotFoundError(path)
        actual_hash = sha256(path)
        if actual_hash != entry.get("sha256"):
            raise ValueError(f"SHA-256 mismatch for original map: {relative_path}")
        with Image.open(path) as image:
            if image.mode != "P":
                raise ValueError(f"training source must be indexed P mode: {relative_path}")
            if image.size != (entry.get("width"), entry.get("height")):
                raise ValueError(f"manifest dimensions disagree for {relative_path}")
            rgba = np.asarray(image.convert("RGBA"), dtype=np.uint8).copy()
        indices, palette_rgba = rgba_to_first_seen_indices(rgba)
        if len(palette_rgba) < 2:
            raise ValueError(f"at least two distinct colors are required: {relative_path}")
        originals.append({
            "design": design, "relativePath": relative_path, "sha256": actual_hash,
            "indices": indices, "palette_rgba": palette_rgba.astype(np.float32),
            "width": int(indices.shape[1]), "height": int(indices.shape[0]),
            "paletteSize": int(len(palette_rgba)),
        })
    if len(originals) < 2:
        raise ValueError("at least two distinct original carpet projects are required for project-level validation")
    return sorted(originals, key=lambda item: item["design"])


def split_by_project(originals: list[dict[str, Any]]) -> tuple[list[dict[str, Any]], list[dict[str, Any]]]:
    ranked = sorted(
        originals,
        key=lambda item: hashlib.sha256(("validation:" + item["design"]).encode("utf-8")).hexdigest(),
    )
    validation = ranked[:1]
    held_out = {item["design"] for item in validation}
    training = [item for item in originals if item["design"] not in held_out]
    if not training:
        raise ValueError("could not create non-empty project-level train and validation splits")
    return training, validation


def make_patch(
    source_map: dict[str, Any], patch_size: int, rng: np.random.Generator, augment: bool
) -> tuple[np.ndarray, np.ndarray]:
    indices = source_map["indices"]
    height, width = indices.shape
    if patch_size > width or patch_size > height:
        raise ValueError(f"patch size {patch_size} exceeds map dimensions for {source_map['design']}")
    x = int(rng.integers(0, width - patch_size + 1))
    y = int(rng.integers(0, height - patch_size + 1))
    target = np.ascontiguousarray(indices[y:y + patch_size, x:x + patch_size], dtype=np.uint8)

    # Discrete palette IDs are degraded only with nearest-neighbor sampling.
    scale = float(rng.choice(np.asarray([0.40, 0.50, 0.60, 0.75], dtype=np.float32)))
    low_side = max(8, int(round(patch_size * scale)))
    low = Image.fromarray(target, mode="L").resize(
        (low_side, low_side), resample=Image.Resampling.NEAREST
    )
    source = np.asarray(low, dtype=np.uint8).copy()
    if augment:
        turns = int(rng.integers(0, 4))
        if turns:
            source, target = np.rot90(source, turns), np.rot90(target, turns)
        if bool(rng.integers(0, 2)):
            source, target = np.fliplr(source), np.fliplr(target)
        if bool(rng.integers(0, 2)):
            source, target = np.flipud(source), np.flipud(target)
    return np.ascontiguousarray(source), np.ascontiguousarray(target)


def to_tensors(
    source: np.ndarray, target: np.ndarray, palette_rgba: np.ndarray
) -> tuple[torch.Tensor, torch.Tensor, torch.Tensor, torch.Tensor]:
    source_t = torch.from_numpy(source.astype(np.int64, copy=False)).unsqueeze(0)
    target_t = torch.from_numpy(target.astype(np.int64, copy=False)).unsqueeze(0)
    palette_t = torch.from_numpy(palette_rgba.astype(np.float32, copy=False)).unsqueeze(0)
    size_t = torch.tensor([[target.shape[0], target.shape[1]]], dtype=torch.long)
    return source_t, palette_t, size_t, target_t


def evaluate(
    model: torch.nn.Module, maps: list[dict[str, Any]], patch_size: int,
    steps: int, seed: int,
) -> dict[str, float]:
    rng = np.random.default_rng(seed)
    model.eval()
    total = model_correct = baseline_correct = 0
    loss_total = 0.0
    with torch.no_grad():
        for _ in range(steps):
            sample = maps[int(rng.integers(0, len(maps)))]
            source, target = make_patch(sample, patch_size, rng, augment=False)
            source_t, palette_t, size_t, target_t = to_tensors(
                source, target, sample["palette_rgba"]
            )
            logits = model(source_t, palette_t, size_t)
            loss_total += float(F.cross_entropy(logits.permute(0, 3, 1, 2), target_t).item())
            nearest = F.interpolate(
                source_t.to(torch.float32).unsqueeze(1),
                size=(patch_size, patch_size), mode="nearest"
            ).squeeze(1).to(torch.long)
            model_correct += int((logits.argmax(dim=-1) == target_t).sum().item())
            baseline_correct += int((nearest == target_t).sum().item())
            total += int(target_t.numel())
    model.train()
    return {
        "crossEntropy": loss_total / max(1, steps),
        "paletteIndexAccuracy": model_correct / max(1, total),
        "nearestNeighborBaselineAccuracy": baseline_correct / max(1, total),
        "pixelCount": total,
    }


def export_and_validate(
    model: torch.nn.Module, output_dir: Path, sample: dict[str, Any],
    patch_size: int, seed: int,
) -> tuple[Path, dict[str, Any]]:
    rng = np.random.default_rng(seed)
    source, target = make_patch(sample, patch_size, rng, augment=False)
    source_t, palette_t, size_t, _ = to_tensors(source, target, sample["palette_rgba"])
    model.eval()
    model_path = output_dir / "carpet-reconstruction.onnx"
    torch.onnx.export(
        model, (source_t, palette_t, size_t), str(model_path),
        input_names=["palette_indices", "palette_rgba", "target_size"],
        output_names=["palette_logits"],
        dynamic_axes={
            "palette_indices": {1: "source_height", 2: "source_width"},
            "palette_rgba": {1: "palette_size"},
            "palette_logits": {1: "target_height", 2: "target_width", 3: "palette_size"},
        },
        opset_version=17, do_constant_folding=True, dynamo=False,
    )
    onnx.checker.check_model(onnx.load(str(model_path)))
    session = ort.InferenceSession(str(model_path), providers=["CPUExecutionProvider"])
    input_types = {item.name: item.type for item in session.get_inputs()}
    output_types = {item.name: item.type for item in session.get_outputs()}
    if input_types != {
        "palette_indices": "tensor(int64)",
        "palette_rgba": "tensor(float)",
        "target_size": "tensor(int64)",
    }:
        raise RuntimeError(f"ONNX inputs do not match application contract: {input_types}")
    if output_types != {"palette_logits": "tensor(float)"}:
        raise RuntimeError(f"ONNX outputs do not match application contract: {output_types}")

    parity_checks = []
    for source_h, source_w, target_h, target_w, palette_size in (
        (24, 31, 48, 62, min(17, sample["paletteSize"])),
        (35, 19, 53, 41, min(11, sample["paletteSize"])),
    ):
        rng_local = np.random.default_rng(seed + source_h)
        indices = rng_local.integers(0, palette_size, (1, source_h, source_w), dtype=np.int64)
        palette = rng_local.random((1, palette_size, 4), dtype=np.float32)
        target_size = np.asarray([[target_h, target_w]], dtype=np.int64)
        ort_output = session.run(
            ["palette_logits"],
            {"palette_indices": indices, "palette_rgba": palette, "target_size": target_size},
        )[0]
        with torch.no_grad():
            torch_output = model(
                torch.from_numpy(indices), torch.from_numpy(palette),
                torch.from_numpy(target_size),
            ).numpy()
        if ort_output.shape != (1, target_h, target_w, palette_size):
            raise RuntimeError(f"ONNX output shape is wrong: {ort_output.shape}")
        if not np.isfinite(ort_output).all():
            raise RuntimeError("ONNX model produced non-finite logits")
        max_error = float(np.max(np.abs(ort_output - torch_output)))
        if not np.allclose(ort_output, torch_output, rtol=2e-3, atol=2e-4):
            raise RuntimeError(f"PyTorch/ONNX parity failed; max abs error={max_error}")
        prediction = np.argmax(ort_output, axis=-1)
        if int(prediction.min()) < 0 or int(prediction.max()) >= palette_size:
            raise RuntimeError("ONNX predicted an index outside the supplied palette")
        parity_checks.append({
            "sourceDimensions": [source_w, source_h],
            "targetDimensions": [target_w, target_h],
            "paletteSize": palette_size,
            "maxAbsoluteTorchOnnxError": max_error,
            "outputShape": list(ort_output.shape),
            "allIndicesWithinPalette": True,
        })
    return model_path, {"runtime": "ONNX Runtime CPU", "dynamicShapeParityChecks": parity_checks}


def train(args: argparse.Namespace) -> dict[str, Any]:
    random.seed(args.seed)
    np.random.seed(args.seed)
    torch.manual_seed(args.seed)
    torch.set_num_threads(max(1, args.cpu_threads))
    originals = load_original_maps(args.manifest, args.repository_root)
    training_maps, validation_maps = split_by_project(originals)
    args.output_dir.mkdir(parents=True, exist_ok=True)

    model = PaletteIndexRestorationNet(channels=args.channels, residual_blocks=4)
    optimizer = torch.optim.AdamW(model.parameters(), lr=args.learning_rate, weight_decay=1e-4)
    rng = np.random.default_rng(args.seed)
    epoch_losses = []
    for epoch in range(args.epochs):
        model.train()
        running = 0.0
        for _ in range(args.steps_per_epoch):
            sample = training_maps[int(rng.integers(0, len(training_maps)))]
            source, target = make_patch(sample, args.patch_size, rng, augment=True)
            source_t, palette_t, size_t, target_t = to_tensors(
                source, target, sample["palette_rgba"]
            )
            optimizer.zero_grad(set_to_none=True)
            logits = model(source_t, palette_t, size_t)
            loss = F.cross_entropy(logits.permute(0, 3, 1, 2), target_t)
            loss.backward()
            torch.nn.utils.clip_grad_norm_(model.parameters(), max_norm=1.0)
            optimizer.step()
            running += float(loss.item())
        row = {"epoch": epoch + 1, "meanTrainingCrossEntropy": running / args.steps_per_epoch}
        epoch_losses.append(row)
        print(json.dumps(row, sort_keys=True), flush=True)

    # Calibrate the residual-vs-nearest-neighbor balance on the held-out
    # design. The same deterministic validation patches are reused for every
    # candidate strength; ties prefer the stronger categorical prior.
    prior_sweep = []
    selected_strength = 3.0
    selected_validation = None
    for candidate_strength in (0.0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0, 12.0, 16.0, 24.0, 32.0, 48.0):
        model.nearest_neighbor_prior_strength = candidate_strength
        candidate_metrics = evaluate(
            model, validation_maps, args.patch_size, args.validation_steps, args.seed + 100_003
        )
        prior_sweep.append({
            "priorStrength": candidate_strength,
            "paletteIndexAccuracy": candidate_metrics["paletteIndexAccuracy"],
            "nearestNeighborBaselineAccuracy": candidate_metrics["nearestNeighborBaselineAccuracy"],
        })
        if (selected_validation is None or
            candidate_metrics["paletteIndexAccuracy"] > selected_validation["paletteIndexAccuracy"] or
            (candidate_metrics["paletteIndexAccuracy"] == selected_validation["paletteIndexAccuracy"] and
             candidate_strength > selected_strength)):
            selected_strength = candidate_strength
            selected_validation = candidate_metrics

    model.nearest_neighbor_prior_strength = selected_strength
    validation = selected_validation
    model_path, runtime_validation = export_and_validate(
        model, args.output_dir, validation_maps[0], args.patch_size, args.seed + 200_003
    )
    model_hash = sha256(model_path)
    manifest = {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "modelFile": model_path.name,
        "sha256": model_hash,
        "inputs": [
            {"name": "palette_indices", "type": "int64", "shape": ["1", "source_height", "source_width"]},
            {"name": "palette_rgba", "type": "float32", "shape": ["1", "palette_size", "4"]},
            {"name": "target_size", "type": "int64", "shape": ["1", "2"]},
        ],
        "outputs": [
            {"name": "palette_logits", "type": "float32", "shape": ["1", "target_height", "target_width", "palette_size"]},
        ],
        "trainingMode": "experimental synthetic self-supervision from hash-verified indexed original maps",
        "limitations": [
            "No RGB derivative was used as a target or pseudo-label.",
            "No human-reviewed source/target pair was used; no pair decision was inferred.",
            "Only six source designs are currently available; this is a research baseline, not a production-quality general model.",
        ],
    }
    manifest_path = args.output_dir / "carpet-reconstruction.manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    report = {
        "schemaVersion": 1,
        "status": "experimental-trained-onnx-model; not production-approved",
        "task": "paired-knot-map-reconstruction",
        "trainingMethod": "synthetic downsampling of indexed original patches with nearest-neighbor label sampling",
        "trainingExamples": args.epochs * args.steps_per_epoch,
        "trainingParameters": {
            "epochs": args.epochs, "stepsPerEpoch": args.steps_per_epoch,
            "validationSteps": args.validation_steps, "patchSize": args.patch_size,
            "channels": args.channels, "learningRate": args.learning_rate, "seed": args.seed,
        },
        "trainingProjects": [
            {"design": item["design"], "relativePath": item["relativePath"], "sha256": item["sha256"]}
            for item in training_maps
        ],
        "validationProjects": [
            {"design": item["design"], "relativePath": item["relativePath"], "sha256": item["sha256"]}
            for item in validation_maps
        ],
        "excludedDerivativePathsUsed": [],
        "approvedHumanPairDecisionsUsed": 0,
        "epochLosses": epoch_losses,
        "validation": validation,
        "nearestNeighborPriorCalibration": {
            "selectedStrength": selected_strength,
            "candidateResults": prior_sweep,
            "selectionMetric": "best palette-index accuracy on deterministic held-out synthetic patches; ties prefer stronger nearest-neighbor prior",
        },
        "onnxRuntimeValidation": runtime_validation,
        "model": {"file": model_path.name, "sha256": model_hash, "manifest": manifest_path.name},
        "warning": "Held-out validation uses synthetic degradation only; it does not establish accuracy on real user-provided reconstruction pairs.",
    }
    (args.output_dir / "training-report.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    return report


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, default=Path("data/raw/manifest.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--output-dir", type=Path, default=Path("trained-model"))
    parser.add_argument("--epochs", type=int, default=12)
    parser.add_argument("--steps-per-epoch", type=int, default=48)
    parser.add_argument("--validation-steps", type=int, default=24)
    parser.add_argument("--patch-size", type=int, default=96)
    parser.add_argument("--channels", type=int, default=48)
    parser.add_argument("--learning-rate", type=float, default=1e-3)
    parser.add_argument("--seed", type=int, default=20261223)
    parser.add_argument("--cpu-threads", type=int, default=2)
    args = parser.parse_args()
    if args.epochs <= 0 or args.steps_per_epoch <= 0 or args.validation_steps <= 0:
        parser.error("epochs, steps-per-epoch, and validation-steps must be positive")
    if args.patch_size < 32 or args.patch_size % 2:
        parser.error("patch-size must be an even integer of at least 32")
    if args.channels < 8 or not (0 < args.learning_rate < 1):
        parser.error("channels must be >=8 and learning-rate must be between zero and one")
    report = train(args)
    print(json.dumps({
        "status": report["status"],
        "trainingExamples": report["trainingExamples"],
        "trainingProjectCount": len(report["trainingProjects"]),
        "validationProjectCount": len(report["validationProjects"]),
        "validation": report["validation"],
        "model": report["model"],
    }, ensure_ascii=False, indent=2), flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
