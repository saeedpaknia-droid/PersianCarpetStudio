#!/usr/bin/env python3
"""Train a shared palette-index U-Net for upscaling and inpainting experiments."""
from __future__ import annotations

import argparse
import copy
import json
import random
from pathlib import Path
from typing import Any

import numpy as np
import torch
from PIL import Image
from torch.nn import functional as F

from training.multitask_palette_unet import MultiTaskPaletteUNet
from training.train_palette_index_model import load_original_maps, split_by_project


def make_upscale_sample(indices: np.ndarray, patch_size: int, rng: np.random.Generator):
    """Return low-resolution categorical input, all-known mask, full target."""
    h, w = indices.shape
    if min(h, w) < patch_size:
        raise ValueError("source map is smaller than requested patch")
    x = int(rng.integers(0, w - patch_size + 1))
    y = int(rng.integers(0, h - patch_size + 1))
    target = np.ascontiguousarray(indices[y:y + patch_size, x:x + patch_size])
    sx = float(rng.choice([0.25, 0.33, 0.5, 0.67, 0.8]))
    sy = float(rng.choice([0.25, 0.33, 0.5, 0.67, 0.8]))
    low_w = max(8, round(patch_size * sx))
    low_h = max(8, round(patch_size * sy))
    source = np.asarray(
        Image.fromarray(target, mode="L").resize((low_w, low_h), Image.Resampling.NEAREST),
        dtype=np.uint8,
    ).copy()
    mask = np.ones(source.shape, dtype=np.float32)
    return source, mask, target


def make_inpaint_sample(indices: np.ndarray, patch_size: int, rng: np.random.Generator):
    """Mask a mixture of rectangular and brush-like regions without label leakage."""
    h, w = indices.shape
    if min(h, w) < patch_size:
        raise ValueError("source map is smaller than requested patch")
    x = int(rng.integers(0, w - patch_size + 1))
    y = int(rng.integers(0, h - patch_size + 1))
    target = np.ascontiguousarray(indices[y:y + patch_size, x:x + patch_size])
    known = np.ones((patch_size, patch_size), dtype=np.float32)
    count = int(rng.integers(1, 4))
    yy, xx = np.ogrid[:patch_size, :patch_size]
    for _ in range(count):
        if bool(rng.integers(0, 2)):
            rw = int(rng.integers(max(4, patch_size // 10), max(5, patch_size // 2)))
            rh = int(rng.integers(max(4, patch_size // 10), max(5, patch_size // 2)))
            left = int(rng.integers(0, max(1, patch_size - rw + 1)))
            top = int(rng.integers(0, max(1, patch_size - rh + 1)))
            known[top:top + rh, left:left + rw] = 0
        else:
            cx = int(rng.integers(0, patch_size))
            cy = int(rng.integers(0, patch_size))
            radius = int(rng.integers(max(2, patch_size // 16), max(3, patch_size // 7)))
            known[((xx - cx) ** 2 + (yy - cy) ** 2) <= radius ** 2] = 0
    if known.mean() < 0.35:
        known.fill(1)
        known[patch_size // 4:3 * patch_size // 4, patch_size // 4:3 * patch_size // 4] = 0
    source = target.copy()
    source[known == 0] = 0  # neutral valid palette ID; hidden labels are not leaked
    return source, known, target


def weighted_palette_loss(
    logits: torch.Tensor, target: torch.Tensor, loss_mask: torch.Tensor | None = None
) -> torch.Tensor:
    """Class-balanced CE; optional mask selects only pixels that need reconstruction."""
    if loss_mask is not None:
        selected = loss_mask.bool()
        if not bool(selected.any()):
            raise ValueError("loss mask must select at least one pixel")
        selected_targets = target[selected]
        selected_logits = logits[selected]
    else:
        selected_targets = target.reshape(-1)
        selected_logits = logits.reshape(-1, logits.shape[-1])
    counts = torch.bincount(selected_targets.reshape(-1), minlength=logits.shape[-1]).float()
    weights = torch.ones_like(counts)
    present = counts > 0
    weights[present] = torch.rsqrt(counts[present])
    weights[present] = (weights[present] / weights[present].mean()).clamp(0.5, 4.0)
    return F.cross_entropy(selected_logits, selected_targets, weight=weights)


def as_batch(source, known, target, palette, task):
    src = torch.from_numpy(np.ascontiguousarray(source).astype(np.int64))[None]
    mask = torch.from_numpy(np.ascontiguousarray(known).astype(np.float32))[None]
    tgt = torch.from_numpy(np.ascontiguousarray(target).astype(np.int64))[None]
    pal = torch.from_numpy(np.asarray(palette, dtype=np.float32))[None]
    size = torch.tensor([[target.shape[0], target.shape[1]]], dtype=torch.long)
    task_id = torch.tensor([task], dtype=torch.long)
    return src, pal, mask, size, task_id, tgt


def evaluate_task(model, maps, patch_size, steps, seed, task):
    rng = np.random.default_rng(seed)
    model.eval()
    correct = total = 0
    losses = []
    with torch.no_grad():
        for _ in range(steps):
            sample = maps[int(rng.integers(0, len(maps)))]
            if task == MultiTaskPaletteUNet.UPSCALE:
                source, mask, target = make_upscale_sample(sample["indices"], patch_size, rng)
            else:
                source, mask, target = make_inpaint_sample(sample["indices"], patch_size, rng)
            batch = as_batch(source, mask, target, sample["palette_rgba"], task)
            src, pal, known, size, task_id, tgt = batch
            logits = model(src, pal, known, size, task_id)
            pred = logits.argmax(-1)
            if task == MultiTaskPaletteUNet.INPAINT:
                missing = known == 0
                losses.append(float(weighted_palette_loss(logits, tgt, missing)))
                correct += int(((pred == tgt) & missing).sum())
                total += int(missing.sum())
            else:
                losses.append(float(weighted_palette_loss(logits, tgt)))
                correct += int((pred == tgt).sum())
                total += int(tgt.numel())
    return {
        "reconstructionPixelAccuracy": correct / max(1, total),
        "weightedCrossEntropy": float(np.mean(losses)),
        "evaluatedPixels": total,
        "accuracyScope": "missing pixels only" if task == MultiTaskPaletteUNet.INPAINT else "all target pixels",
    }


def evaluate_baseline_task(maps, patch_size, steps, seed, task):
    """Deterministic non-neural baselines evaluated on task samples."""
    rng = np.random.default_rng(seed)
    correct = total = 0
    for _ in range(steps):
        sample = maps[int(rng.integers(0, len(maps)))]
        if task == MultiTaskPaletteUNet.UPSCALE:
            source, _, target = make_upscale_sample(sample["indices"], patch_size, rng)
            prediction = np.asarray(
                Image.fromarray(source, mode="L").resize(
                    (patch_size, patch_size), Image.Resampling.NEAREST
                ), dtype=np.uint8
            )
            correct += int((prediction == target).sum())
            total += int(target.size)
        else:
            source, known, target = make_inpaint_sample(sample["indices"], patch_size, rng)
            visible = source[known == 1]
            palette_id = int(np.bincount(visible.astype(np.int64)).argmax()) if visible.size else 0
            missing = known == 0
            correct += int(((np.full(target.shape, palette_id) == target) & missing).sum())
            total += int(missing.sum())
    return {
        "reconstructionPixelAccuracy": correct / max(1, total),
        "evaluatedPixels": total,
        "accuracyScope": "missing pixels only" if task == MultiTaskPaletteUNet.INPAINT else "all target pixels",
        "method": "nearest-neighbor resize" if task == MultiTaskPaletteUNet.UPSCALE else "most-frequent-visible-palette-index",
    }


def train(args):
    random.seed(args.seed)
    np.random.seed(args.seed)
    torch.manual_seed(args.seed)
    torch.set_num_threads(max(1, args.cpu_threads))
    maps = load_original_maps(args.manifest, args.repository_root)
    train_maps, calibration_maps, final_maps = split_by_project(maps)
    model = MultiTaskPaletteUNet(base_channels=args.channels)
    optimizer = torch.optim.AdamW(model.parameters(), lr=args.learning_rate, weight_decay=1e-4)
    rng = np.random.default_rng(args.seed)
    best_state = None
    best_score = -1.0
    best_epoch = 0
    history = []
    for epoch in range(args.epochs):
        model.train()
        task_losses = {0: [], 1: []}
        for step in range(args.steps_per_epoch):
            task = step % 2
            sample = train_maps[int(rng.integers(0, len(train_maps)))]
            maker = make_upscale_sample if task == 0 else make_inpaint_sample
            source, mask, target = maker(sample["indices"], args.patch_size, rng)
            batch = as_batch(source, mask, target, sample["palette_rgba"], task)
            src, pal, known, size, task_id, tgt = batch
            optimizer.zero_grad(set_to_none=True)
            logits = model(src, pal, known, size, task_id)
            loss = weighted_palette_loss(
                logits, tgt, (known == 0) if task == MultiTaskPaletteUNet.INPAINT else None
            )
            loss.backward()
            torch.nn.utils.clip_grad_norm_(model.parameters(), 1.0)
            optimizer.step()
            task_losses[task].append(float(loss.detach()))
        row = {
            "epoch": epoch + 1,
            "upscaleLoss": float(np.mean(task_losses[0])) if task_losses[0] else None,
            "inpaintLoss": float(np.mean(task_losses[1])) if task_losses[1] else None,
        }
        if (epoch + 1) % args.eval_every == 0 or epoch + 1 == args.epochs:
            up = evaluate_task(model, calibration_maps, args.patch_size, args.eval_steps, args.seed + 1000, 0)
            ip = evaluate_task(model, calibration_maps, args.patch_size, args.eval_steps, args.seed + 2000, 1)
            row["calibrationUpscale"] = up
            row["calibrationInpaint"] = ip
            score = (
                up["reconstructionPixelAccuracy"] + ip["reconstructionPixelAccuracy"]
            ) / 2
            if score > best_score:
                best_score, best_epoch = score, epoch + 1
                best_state = copy.deepcopy(model.state_dict())
        history.append(row)
        print(json.dumps(row, sort_keys=True), flush=True)
    if best_state is None:
        raise RuntimeError("no calibration checkpoint was selected")
    model.load_state_dict(best_state)
    final_up = evaluate_task(model, final_maps, args.patch_size, args.final_steps, args.seed + 3000, 0)
    final_ip = evaluate_task(model, final_maps, args.patch_size, args.final_steps, args.seed + 4000, 1)
    baseline_up = evaluate_baseline_task(final_maps, args.patch_size, args.final_steps, args.seed + 3000, 0)
    baseline_ip = evaluate_baseline_task(final_maps, args.patch_size, args.final_steps, args.seed + 4000, 1)
    args.output_dir.mkdir(parents=True, exist_ok=True)
    checkpoint = args.output_dir / "multitask-palette-unet.pt"
    torch.save({"state_dict": model.state_dict(), "base_channels": args.channels, "tasks": ["upscale", "inpaint"]}, checkpoint)
    report = {
        "status": "experimental-checkpoint-not-production-approved",
        "architecture": "shared-multi-task-palette-index-u-net",
        "tasks": ["upscale", "inpaint"],
        "bestEpoch": best_epoch,
        "trainingExamples": args.epochs * args.steps_per_epoch,
        "trainingProjects": [x["design"] for x in train_maps],
        "calibrationProjects": [x["design"] for x in calibration_maps],
        "finalTestProjects": [x["design"] for x in final_maps],
        "calibrationSelection": "mean of task-specific pixel accuracy",
        "independentFinalTest": {
            "upscale": {"model": final_up, "baseline": baseline_up,
                        "deltaPercentagePoints": 100 * (final_up["reconstructionPixelAccuracy"] - baseline_up["reconstructionPixelAccuracy"])},
            "inpaint": {"model": final_ip, "baseline": baseline_ip,
                        "deltaPercentagePoints": 100 * (final_ip["reconstructionPixelAccuracy"] - baseline_ip["reconstructionPixelAccuracy"])}
        },
        "checkpoint": checkpoint.name,
        "limitations": [
            "Synthetic degradation and masks only; no reviewed damaged/restored pairs used.",
            "One calibration project and one independent final-test project.",
            "PyTorch checkpoint only; ONNX export and desktop integration are separate future steps."
        ],
        "history": history,
    }
    (args.output_dir / "training-report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"finalTest": report["independentFinalTest"], "bestEpoch": best_epoch}, sort_keys=True), flush=True)
    return report


def parse_args():
    parser = argparse.ArgumentParser()
    parser.add_argument("--manifest", type=Path, default=Path("data/raw/manifest.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--output-dir", type=Path, default=Path("multitask-trained-model"))
    parser.add_argument("--epochs", type=int, default=80)
    parser.add_argument("--steps-per-epoch", type=int, default=100)
    parser.add_argument("--eval-steps", type=int, default=32)
    parser.add_argument("--final-steps", type=int, default=64)
    parser.add_argument("--eval-every", type=int, default=2)
    parser.add_argument("--patch-size", type=int, default=64)
    parser.add_argument("--channels", type=int, default=16)
    parser.add_argument("--learning-rate", type=float, default=0.0005)
    parser.add_argument("--seed", type=int, default=20261227)
    parser.add_argument("--cpu-threads", type=int, default=2)
    args = parser.parse_args()
    if min(args.epochs, args.steps_per_epoch, args.eval_steps, args.final_steps, args.eval_every) < 1:
        parser.error("training and evaluation counts must be positive")
    return args


if __name__ == "__main__":
    train(parse_args())
