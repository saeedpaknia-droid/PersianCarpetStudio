#!/usr/bin/env python3
"""Create a same-input visual comparison for the 32/64/96 palette models."""
from __future__ import annotations

import json
from pathlib import Path

import numpy as np
import onnxruntime as ort
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
MODEL_DIRS = {
    "32x32": ROOT / "artifacts" / "32",
    "64x64": ROOT / "artifacts" / "64",
    "96x96": ROOT / "artifacts" / "96",
}
SOURCE_IMAGE = ROOT / "data/raw/Derakhti/derkhti orginal.bmp"
OUT = ROOT / "visual-model-review"
PATCH = 96
LOW = 48
SCALE = 4


def indexed_palette(image: Image.Image) -> tuple[np.ndarray, np.ndarray]:
    rgba = np.asarray(image.convert("RGBA"), dtype=np.uint8)
    flat = np.ascontiguousarray(rgba).reshape(-1, 4)
    packed = flat.view(np.dtype((np.void, 4))).reshape(-1)
    _, first_positions, inverse = np.unique(packed, return_index=True, return_inverse=True)
    order = np.argsort(first_positions)
    remap = np.empty(len(order), dtype=np.uint8)
    remap[order] = np.arange(len(order), dtype=np.uint8)
    indices = remap[inverse].reshape(rgba.shape[:2])
    palette = flat[first_positions[order]].astype(np.float32) / 255.0
    return indices, palette


def colorize(indices: np.ndarray, palette: np.ndarray) -> Image.Image:
    colors = np.clip(np.rint(palette * 255.0), 0, 255).astype(np.uint8)
    return Image.fromarray(colors[indices], mode="RGBA").convert("RGB")


def main() -> None:
    with Image.open(SOURCE_IMAGE) as image:
        if image.mode != "P":
            raise ValueError(f"Expected indexed P-mode source, got {image.mode}")
        full_indices, palette = indexed_palette(image)
    if len(palette) > 256:
        raise ValueError("Palette exceeds 256 colors")
    height, width = full_indices.shape
    if width < PATCH or height < PATCH:
        raise ValueError("Held-out source is smaller than the review patch")

    left = (width - PATCH) // 2
    top = (height - PATCH) // 2
    target = np.ascontiguousarray(full_indices[top:top + PATCH, left:left + PATCH])
    low_image = Image.fromarray(target, mode="L").resize((LOW, LOW), Image.Resampling.NEAREST)
    source = np.asarray(low_image, dtype=np.uint8).copy()

    yy = np.floor(np.arange(PATCH) * LOW / PATCH).astype(np.int64)
    xx = np.floor(np.arange(PATCH) * LOW / PATCH).astype(np.int64)
    baseline = source[yy[:, None], xx[None, :]]

    predictions: dict[str, np.ndarray] = {}
    metrics: dict[str, dict[str, float]] = {}
    feed = {
        "palette_indices": source[None].astype(np.int64),
        "palette_rgba": palette[None].astype(np.float32),
        "target_size": np.asarray([[PATCH, PATCH]], dtype=np.int64),
    }
    for label, directory in MODEL_DIRS.items():
        model_path = directory / "carpet-reconstruction.onnx"
        if not model_path.is_file():
            raise FileNotFoundError(model_path)
        session = ort.InferenceSession(str(model_path), providers=["CPUExecutionProvider"])
        logits = session.run(["palette_logits"], feed)[0]
        if logits.shape != (1, PATCH, PATCH, len(palette)):
            raise ValueError(f"{label}: unexpected ONNX output shape {logits.shape}")
        prediction = np.argmax(logits[0], axis=-1).astype(np.uint8)
        predictions[label] = prediction
        correct = prediction == target
        per_class = []
        for class_id in np.unique(target):
            mask = target == class_id
            per_class.append(float(np.mean(correct[mask])))
        metrics[label] = {
            "pixelAccuracy": float(np.mean(correct)),
            "macroPaletteAccuracy": float(np.mean(per_class)),
            "differentPixels": int(np.count_nonzero(~correct)),
        }

    baseline_correct = baseline == target
    metrics["nearest-neighbor"] = {
        "pixelAccuracy": float(np.mean(baseline_correct)),
        "macroPaletteAccuracy": float(np.mean([
            np.mean(baseline_correct[target == class_id]) for class_id in np.unique(target)
        ])),
        "differentPixels": int(np.count_nonzero(~baseline_correct)),
    }

    OUT.mkdir(parents=True, exist_ok=True)
    panels = [
        ("Original target", colorize(target, palette)),
        ("Nearest-neighbor", colorize(baseline, palette)),
        ("Model 32x32", colorize(predictions["32x32"], palette)),
        ("Model 64x64", colorize(predictions["64x64"], palette)),
        ("Model 96x96", colorize(predictions["96x96"], palette)),
    ]
    panel_w = PATCH * SCALE
    label_h = 34
    canvas = Image.new("RGB", (panel_w * len(panels), panel_w + label_h), "white")
    draw = ImageDraw.Draw(canvas)
    for index, (label, panel) in enumerate(panels):
        panel = panel.resize((panel_w, panel_w), Image.Resampling.NEAREST)
        x = index * panel_w
        canvas.paste(panel, (x, label_h))
        draw.text((x + 8, 9), label, fill="black")
    canvas.save(OUT / "visual-comparison.png")

    error_panels = [("Nearest-neighbor", baseline)] + [
        (label, predictions[label]) for label in ("32x32", "64x64", "96x96")
    ]
    error_w = panel_w
    error_canvas = Image.new("RGB", (error_w * len(error_panels), panel_w + label_h), "white")
    error_draw = ImageDraw.Draw(error_canvas)
    for index, (label, prediction) in enumerate(error_panels):
        mismatch = prediction != target
        error_image = np.zeros((PATCH, PATCH, 3), dtype=np.uint8)
        error_image[:] = (235, 235, 235)
        error_image[mismatch] = (220, 35, 35)
        panel = Image.fromarray(error_image).resize((panel_w, panel_w), Image.Resampling.NEAREST)
        x = index * error_w
        error_canvas.paste(panel, (x, label_h))
        error_draw.text((x + 8, 9), f"{label} errors", fill="black")
    error_canvas.save(OUT / "error-comparison.png")

    report = {
        "purpose": "Qualitative same-input comparison; not a replacement for the full independent test.",
        "heldOutDesign": "Derakhti",
        "sourceImage": "data/raw/Derakhti/derkhti orginal.bmp",
        "sourceSha256": "f1e076c0c072d36e4fc2b2bb975b7817a29b18035d27fbe0de321bafa41b0c3c",
        "crop": {"left": left, "top": top, "width": PATCH, "height": PATCH},
        "input": {"width": LOW, "height": LOW, "downsample": "nearest-neighbor"},
        "target": {"width": PATCH, "height": PATCH, "paletteSize": int(len(palette))},
        "metrics": metrics,
    }
    (OUT / "visual-comparison.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
