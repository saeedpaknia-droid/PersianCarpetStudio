#!/usr/bin/env python3
"""Evaluate a trained carpet model against nearest-neighbor resizing."""
from __future__ import annotations

import argparse
import json
from collections import defaultdict
from pathlib import Path
from typing import Any

import torch
from torch.nn import functional as F

try:
    from .model import CarpetReconstructionNet
    from .prepare_dataset import DatasetError
    from .train_model import _load_split, _tensor_pair
except ImportError:
    from model import CarpetReconstructionNet
    from prepare_dataset import DatasetError
    from train_model import _load_split, _tensor_pair


def _score(target: torch.Tensor, predicted: torch.Tensor) -> dict[str, Any]:
    if target.shape != predicted.shape:
        raise ValueError("Prediction and target map dimensions differ.")
    total = int(target.numel())
    correct_mask = predicted == target
    correct = int(correct_mask.sum().item())
    class_scores: dict[str, dict[str, int | float]] = {}
    for palette_index in torch.unique(target).tolist():
        mask = target == int(palette_index)
        support = int(mask.sum().item())
        class_correct = int((correct_mask & mask).sum().item())
        class_scores[str(int(palette_index))] = {
            "targetKnots": support,
            "correctKnots": class_correct,
            "recall": class_correct / support if support else 0.0,
        }
    return {
        "totalKnots": total,
        "correctKnots": correct,
        "exactKnotAccuracy": correct / total if total else 0.0,
        "exactMapMatch": bool(correct == total),
        "perPaletteIndex": class_scores,
    }


def evaluate(
    checkpoint_path: Path,
    input_dir: Path,
    index_path: Path,
    split: str = "validation",
    device_name: str = "cpu",
) -> dict[str, Any]:
    if split not in ("train", "validation"):
        raise ValueError("split must be 'train' or 'validation'.")
    if device_name == "cuda" and not torch.cuda.is_available():
        raise RuntimeError("CUDA was requested but is not available.")
    device = torch.device(
        "cuda" if device_name == "cuda" or
        (device_name == "auto" and torch.cuda.is_available()) else "cpu"
    )
    pairs = _load_split(input_dir.resolve(), index_path.resolve(), split)
    if not pairs:
        raise DatasetError(f"The dataset index contains no {split} samples.")

    checkpoint = torch.load(checkpoint_path, map_location=device, weights_only=True)
    required = ("state_dict", "hidden_channels", "residual_blocks")
    if not isinstance(checkpoint, dict) or any(key not in checkpoint for key in required):
        raise ValueError("Checkpoint is missing the supported model configuration.")
    model = CarpetReconstructionNet(
        hidden_channels=int(checkpoint["hidden_channels"]),
        residual_blocks=int(checkpoint["residual_blocks"]),
    ).to(device)
    model.load_state_dict(checkpoint["state_dict"])
    model.eval()

    sample_results: list[dict[str, Any]] = []
    project_totals: dict[str, dict[str, int]] = defaultdict(
        lambda: {"modelCorrect": 0, "baselineCorrect": 0, "targetKnots": 0, "samples": 0}
    )
    palette_totals: dict[str, dict[str, int]] = defaultdict(
        lambda: {"targetKnots": 0, "modelCorrect": 0, "baselineCorrect": 0}
    )
    model_correct = baseline_correct = total_knots = exact_maps = 0

    with torch.no_grad():
        for sample_path in pairs:
            sample = json.loads(sample_path.read_text(encoding="utf-8"))
            source_indices, palette_rgba, target_size, target = _tensor_pair(sample_path, device)
            logits = model(source_indices, palette_rgba, target_size)
            predicted = logits.argmax(dim=-1)
            baseline = F.interpolate(
                source_indices.to(torch.float32).unsqueeze(1),
                size=(int(target_size[0, 0]), int(target_size[0, 1])),
                mode="nearest",
            ).squeeze(1).to(torch.long)
            model_score = _score(target, predicted)
            baseline_score = _score(target, baseline)
            project = sample["projectName"]
            cells = model_score["totalKnots"]
            model_correct += model_score["correctKnots"]
            baseline_correct += baseline_score["correctKnots"]
            total_knots += cells
            exact_maps += int(model_score["exactMapMatch"])
            stats = project_totals[project]
            stats["modelCorrect"] += model_score["correctKnots"]
            stats["baselineCorrect"] += baseline_score["correctKnots"]
            stats["targetKnots"] += cells
            stats["samples"] += 1
            for palette_index, class_score in model_score["perPaletteIndex"].items():
                aggregate = palette_totals[palette_index]
                aggregate["targetKnots"] += int(class_score["targetKnots"])
                aggregate["modelCorrect"] += int(class_score["correctKnots"])
                baseline_class = baseline_score["perPaletteIndex"].get(
                    palette_index, {"correctKnots": 0}
                )
                aggregate["baselineCorrect"] += int(baseline_class["correctKnots"])
            sample_results.append({
                "file": sample_path.name,
                "projectName": project,
                "dimensions": {
                    "source": [sample["source"]["width"], sample["source"]["height"]],
                    "target": [sample["target"]["width"], sample["target"]["height"]],
                },
                "model": model_score,
                "nearestNeighborBaseline": baseline_score,
            })

    return {
        "schemaVersion": 1,
        "task": "carpet-model-quality-evaluation",
        "split": split,
        "device": str(device),
        "sampleCount": len(pairs),
        "summary": {
            "totalKnots": total_knots,
            "exactMapMatches": exact_maps,
            "modelExactKnotAccuracy": model_correct / total_knots,
            "nearestNeighborExactKnotAccuracy": baseline_correct / total_knots,
            "improvementOverNearestNeighbor": (model_correct - baseline_correct) / total_knots,
        },
        "projects": {
            name: {
                **values,
                "modelExactKnotAccuracy": values["modelCorrect"] / values["targetKnots"],
                "nearestNeighborExactKnotAccuracy": values["baselineCorrect"] / values["targetKnots"],
            }
            for name, values in sorted(project_totals.items())
        },
        "paletteIndexAccuracy": {
            key: {
                **values,
                "modelRecall": values["modelCorrect"] / values["targetKnots"],
                "nearestNeighborRecall": values["baselineCorrect"] / values["targetKnots"],
            }
            for key, values in sorted(palette_totals.items(), key=lambda item: int(item[0]))
        },
        "samples": sample_results,
        "interpretation": (
            "Compare model accuracy with the nearest-neighbor baseline and inspect per-project "
            "and per-palette results. This report is a measurement, not a guarantee of design quality."
        ),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--checkpoint", type=Path, required=True)
    parser.add_argument("--input-dir", type=Path, required=True)
    parser.add_argument("--index-path", type=Path, default=Path("training/prepared/dataset-index.json"))
    parser.add_argument("--split", choices=("train", "validation"), default="validation")
    parser.add_argument("--device", choices=("auto", "cpu", "cuda"), default="cpu")
    parser.add_argument("--output", type=Path, default=Path("training/output/evaluation-report.json"))
    args = parser.parse_args()
    report = evaluate(args.checkpoint, args.input_dir, args.index_path, args.split, args.device)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\\n", encoding="utf-8")
    print(json.dumps(report["summary"], ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
