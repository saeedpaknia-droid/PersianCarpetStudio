#!/usr/bin/env python3
"""Train and export a palette-index-preserving Persian carpet ONNX model."""
from __future__ import annotations

import argparse
import hashlib
import json
import random
from pathlib import Path
from typing import Any

import torch
from torch.nn import functional as F

try:
    from .model import CarpetReconstructionNet
    from .prepare_dataset import DatasetError, validate_sample
except ImportError:
    from model import CarpetReconstructionNet
    from prepare_dataset import DatasetError, validate_sample


def _tensor_pair(sample_path: Path, device: torch.device) -> tuple[torch.Tensor, ...]:
    sample = json.loads(sample_path.read_text(encoding="utf-8"))
    source = sample["source"]
    target = sample["target"]
    palette = source["palette"]
    palette_rgba = torch.tensor(
        [[color[channel] / 255.0 for channel in ("red", "green", "blue", "alpha")]
         for color in palette],
        dtype=torch.float32,
        device=device,
    ).unsqueeze(0)
    source_indices = torch.tensor(
        source["paletteIndices"], dtype=torch.long, device=device
    ).reshape(1, source["height"], source["width"])
    target_indices = torch.tensor(
        target["paletteIndices"], dtype=torch.long, device=device
    ).reshape(1, target["height"], target["width"])
    target_size = torch.tensor(
        [[target["height"], target["width"]]], dtype=torch.long, device=device
    )
    return source_indices, palette_rgba, target_size, target_indices


def _load_split(
    input_dir: Path, index_path: Path, split: str
) -> list[Path]:
    index = json.loads(index_path.read_text(encoding="utf-8"))
    if index.get("schemaVersion") != 1 or index.get("task") != "paired-knot-map-reconstruction":
        raise DatasetError("Unsupported dataset index schema or task.")
    selected = [item for item in index.get("samples", []) if item.get("split") == split]
    pairs: list[Path] = []
    for item in selected:
        filename = item.get("file")
        if not isinstance(filename, str) or Path(filename).name != filename:
            raise DatasetError("Dataset index contains an unsafe sample filename.")
        sample_path = input_dir / filename
        validate_sample(sample_path)
        pairs.append(sample_path)
    return pairs


def _evaluate(
    model: torch.nn.Module, pairs: list[Path], device: torch.device
) -> tuple[float, float]:
    if not pairs:
        return float("nan"), float("nan")
    model.eval()
    total_loss = 0.0
    correct = 0
    count = 0
    with torch.no_grad():
        for sample_path in pairs:
            source_indices, palette_rgba, target_size, target = _tensor_pair(sample_path, device)
            logits = model(source_indices, palette_rgba, target_size)
            loss = F.cross_entropy(logits.permute(0, 3, 1, 2), target)
            total_loss += float(loss.item())
            predicted = logits.argmax(dim=-1)
            correct += int((predicted == target).sum().item())
            count += target.numel()
    return total_loss / len(pairs), correct / count if count else 0.0


def _verify_onnx(
    model_path: Path, example: tuple[torch.Tensor, ...]
) -> None:
    try:
        import numpy as np
        import onnx
        import onnxruntime as ort
    except ImportError as exc:
        raise RuntimeError(
            "Install training/requirements.txt to validate the exported ONNX model."
        ) from exc

    onnx.checker.check_model(onnx.load(str(model_path)))
    session = ort.InferenceSession(
        str(model_path), providers=["CPUExecutionProvider"]
    )
    inputs = {item.name: item for item in session.get_inputs()}
    outputs = {item.name: item for item in session.get_outputs()}
    if set(inputs) != {"palette_indices", "palette_rgba", "target_size"}:
        raise RuntimeError("Exported ONNX input names do not match the desktop contract.")
    if set(outputs) != {"palette_logits"}:
        raise RuntimeError("Exported ONNX output names do not match the desktop contract.")
    expected_types = {
        "palette_indices": "tensor(int64)",
        "palette_rgba": "tensor(float)",
        "target_size": "tensor(int64)",
    }
    for name, expected_type in expected_types.items():
        if inputs[name].type != expected_type:
            raise RuntimeError(f"Exported ONNX input '{name}' has the wrong element type.")
    if outputs["palette_logits"].type != "tensor(float)":
        raise RuntimeError("Exported ONNX logits must be float32.")
    if len(inputs["palette_indices"].shape) != 3 or inputs["palette_indices"].shape[0] != 1:
        raise RuntimeError("Exported palette_indices shape is not [1, source_height, source_width].")
    if any(isinstance(dimension, int) for dimension in inputs["palette_indices"].shape[1:]):
        raise RuntimeError("Exported source dimensions must be dynamic.")
    if len(inputs["palette_rgba"].shape) != 3 or inputs["palette_rgba"].shape[0] != 1 or inputs["palette_rgba"].shape[2] != 4:
        raise RuntimeError("Exported palette_rgba shape is not [1, palette_size, 4].")
    if inputs["palette_rgba"].shape[1] is not None and isinstance(inputs["palette_rgba"].shape[1], int):
        raise RuntimeError("Exported palette size must be dynamic.")
    if inputs["target_size"].shape != [1, 2]:
        raise RuntimeError("Exported target_size shape must be [1, 2].")
    output_shape = outputs["palette_logits"].shape
    if len(output_shape) != 4 or output_shape[0] != 1:
        raise RuntimeError("Exported palette_logits shape is not [1, target_height, target_width, palette_size].")
    if any(isinstance(dimension, int) for dimension in output_shape[1:]):
        raise RuntimeError("Exported target dimensions and palette size must be dynamic.")

    source_indices, palette_rgba, target_size, _ = example
    feeds = [{
        "palette_indices": source_indices.detach().cpu().numpy().astype(np.int64, copy=False),
        "palette_rgba": palette_rgba.detach().cpu().numpy().astype(np.float32, copy=False),
        "target_size": target_size.detach().cpu().numpy().astype(np.int64, copy=False),
    }]
    rng = np.random.default_rng(1729)
    palette_size = int(palette_rgba.shape[1]) + 1
    source_height = max(2, int(source_indices.shape[1]) - 1)
    source_width = max(2, int(source_indices.shape[2]) + 1)
    target_height = max(2, int(target_size[0, 0].item()) - 1)
    target_width = max(2, int(target_size[0, 1].item()) + 1)
    feeds.append({
        "palette_indices": rng.integers(
            0, palette_size, size=(1, source_height, source_width), dtype=np.int64
        ),
        "palette_rgba": rng.random((1, palette_size, 4), dtype=np.float32),
        "target_size": np.asarray([[target_height, target_width]], dtype=np.int64),
    })

    for feed in feeds:
        logits = session.run(["palette_logits"], feed)[0]
        expected = (
            1,
            int(feed["target_size"][0, 0]),
            int(feed["target_size"][0, 1]),
            int(feed["palette_rgba"].shape[1]),
        )
        if logits.shape != expected or not np.isfinite(logits).all():
            raise RuntimeError(
                f"ONNX runtime output {logits.shape} does not match expected {expected}."
            )


def _export(
    model: torch.nn.Module,
    example: tuple[torch.Tensor, ...],
    output_path: Path,
    epochs: int,
    best_validation_accuracy: float,
) -> Path:
    output_path.parent.mkdir(parents=True, exist_ok=True)
    model.eval()
    source_indices, palette_rgba, target_size, _ = example
    torch.onnx.export(
        model,
        (source_indices, palette_rgba, target_size),
        str(output_path),
        input_names=["palette_indices", "palette_rgba", "target_size"],
        output_names=["palette_logits"],
        dynamic_axes={
            "palette_indices": {1: "source_height", 2: "source_width"},
            "palette_rgba": {1: "palette_size"},
            "palette_logits": {1: "target_height", 2: "target_width", 3: "palette_size"},
        },
        opset_version=18,
        dynamo=False,
    )
    _verify_onnx(output_path, example)
    digest = hashlib.sha256(output_path.read_bytes()).hexdigest().upper()
    manifest = {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction",
        "modelFile": output_path.name,
        "sha256": digest,
        "inputs": [
            {"name": "palette_indices", "type": "int64", "shape": ["1", "source_height", "source_width"]},
            {"name": "palette_rgba", "type": "float32", "shape": ["1", "palette_size", "4"]},
            {"name": "target_size", "type": "int64", "shape": ["1", "2"]},
        ],
        "outputs": [
            {"name": "palette_logits", "type": "float32", "shape": ["1", "target_height", "target_width", "palette_size"]},
        ],
        "training": {
            "epochs": epochs,
            "bestValidationExactKnotAccuracy": (
                None if best_validation_accuracy != best_validation_accuracy
                else best_validation_accuracy
            ),
            "architecture": "palette-aware-residual-cnn-v1",
        },
    }
    manifest_path = output_path.with_suffix(".manifest.json")
    manifest_path.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    return manifest_path


def train(args: argparse.Namespace) -> dict[str, Any]:
    random.seed(args.seed)
    torch.manual_seed(args.seed)
    if torch.cuda.is_available():
        torch.cuda.manual_seed_all(args.seed)

    if args.device == "cuda" and not torch.cuda.is_available():
        raise RuntimeError("CUDA was requested but is not available.")
    device = torch.device(
        "cuda" if args.device == "cuda" or (args.device == "auto" and torch.cuda.is_available())
        else "cpu"
    )

    input_dir = args.input_dir.resolve()
    index_path = args.index_path.resolve()
    train_pairs = _load_split(input_dir, index_path, "train")
    validation_pairs = _load_split(input_dir, index_path, "validation")
    if not train_pairs:
        raise DatasetError("The dataset index contains no training samples.")
    if args.epochs <= 0 or args.learning_rate <= 0:
        raise ValueError("epochs and learning-rate must be positive.")

    model = CarpetReconstructionNet(
        hidden_channels=args.hidden_channels,
        residual_blocks=args.residual_blocks,
    ).to(device)
    optimizer = torch.optim.AdamW(model.parameters(), lr=args.learning_rate)
    best_metric = float("-inf")
    best_state: dict[str, torch.Tensor] | None = None
    best_validation_accuracy = float("nan")
    history: list[dict[str, float]] = []

    for epoch in range(1, args.epochs + 1):
        model.train()
        running_loss = 0.0
        for pair_index in torch.randperm(len(train_pairs)).tolist():
            source_indices, palette_rgba, target_size, target = _tensor_pair(
                train_pairs[pair_index], device
            )
            optimizer.zero_grad(set_to_none=True)
            logits = model(source_indices, palette_rgba, target_size)
            loss = F.cross_entropy(logits.permute(0, 3, 1, 2), target)
            loss.backward()
            torch.nn.utils.clip_grad_norm_(model.parameters(), max_norm=1.0)
            optimizer.step()
            running_loss += float(loss.detach().item())

        validation_loss, validation_accuracy = _evaluate(model, validation_pairs, device)
        train_loss = running_loss / len(train_pairs)
        metric = validation_accuracy if validation_pairs else -train_loss
        history.append({
            "epoch": float(epoch),
            "trainLoss": train_loss,
            "validationLoss": validation_loss,
            "validationExactKnotAccuracy": validation_accuracy,
        })
        if metric > best_metric:
            best_metric = metric
            best_validation_accuracy = validation_accuracy
            best_state = {
                name: tensor.detach().cpu().clone()
                for name, tensor in model.state_dict().items()
            }
        print(
            f"epoch {epoch}/{args.epochs} "
            f"train_loss={train_loss:.6f} "
            f"validation_loss={validation_loss:.6f} "
            f"validation_exact_knot_accuracy={validation_accuracy:.4%}"
        )

    if best_state is None:
        raise RuntimeError("Training did not produce a model checkpoint.")
    model.load_state_dict(best_state)
    model.to(device)
    checkpoint_path = args.checkpoint.resolve()
    checkpoint_path.parent.mkdir(parents=True, exist_ok=True)
    torch.save({
        "state_dict": best_state,
        "hidden_channels": args.hidden_channels,
        "residual_blocks": args.residual_blocks,
        "seed": args.seed,
        "history": history,
    }, checkpoint_path)

    manifest_path = _export(
        model, _tensor_pair(train_pairs[0], device), args.onnx_output.resolve(),
        args.epochs, best_validation_accuracy,
    )
    return {
        "device": str(device),
        "trainingSamples": len(train_pairs),
        "validationSamples": len(validation_pairs),
        "checkpoint": str(checkpoint_path),
        "manifest": str(manifest_path),
        "history": history,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input-dir", type=Path, required=True)
    parser.add_argument("--index-path", type=Path, default=Path("training/prepared/dataset-index.json"))
    parser.add_argument("--epochs", type=int, default=30)
    parser.add_argument("--learning-rate", type=float, default=0.001)
    parser.add_argument("--hidden-channels", type=int, default=32)
    parser.add_argument("--residual-blocks", type=int, default=3)
    parser.add_argument("--seed", type=int, default=1729)
    parser.add_argument("--device", choices=("auto", "cpu", "cuda"), default="cpu")
    parser.add_argument("--checkpoint", type=Path, default=Path("training/output/carpet-model.pt"))
    parser.add_argument("--onnx-output", type=Path, default=Path("training/output/carpet-reconstruction.onnx"))
    args = parser.parse_args()
    result = train(args)
    print(json.dumps({
        key: value for key, value in result.items() if key != "history"
    }, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
