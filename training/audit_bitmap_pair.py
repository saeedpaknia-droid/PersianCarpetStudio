#!/usr/bin/env python3
"""Audit an RGB resized carpet map against an indexed original BMP palette.

Requires NumPy and Pillow: python -m pip install numpy Pillow
The script does not train a model and does not geometrically register the maps.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path
from typing import Any

import numpy as np
from PIL import Image


PALETTE_CHUNK_SIZE = 8_192


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def _map_to_palette(
    rgb: np.ndarray, used_indices: np.ndarray, palette_rgb: np.ndarray
) -> tuple[np.ndarray, np.ndarray]:
    """Map unique RGB values to nearest used indices in bounded-memory chunks.

    Packing 24-bit RGB values lets us search a small unique-color table instead
    of repeating the same palette comparison for millions of pixels. The
    sorted used-index list plus first-minimum argmin keeps the documented
    lowest-index tie-break deterministic.
    """
    pixels = np.asarray(rgb, dtype=np.uint8).reshape(-1, 3)
    palette_indices = np.asarray(used_indices, dtype=np.uint8)
    palette = np.asarray(palette_rgb, dtype=np.int32)
    if pixels.size == 0 or palette_indices.size == 0 or palette.shape != (len(palette_indices), 3):
        raise ValueError("RGB pixels and a non-empty three-channel palette are required")

    packed = (
        (pixels[:, 0].astype(np.uint32) << 16)
        | (pixels[:, 1].astype(np.uint32) << 8)
        | pixels[:, 2].astype(np.uint32)
    )
    unique_packed, inverse = np.unique(packed, return_inverse=True)
    unique_rgb = np.stack((
        (unique_packed >> 16) & 255,
        (unique_packed >> 8) & 255,
        unique_packed & 255,
    ), axis=1).astype(np.int32, copy=False)

    unique_mapped = np.empty(len(unique_rgb), dtype=np.uint8)
    unique_distances = np.empty(len(unique_rgb), dtype=np.int32)
    for start in range(0, len(unique_rgb), PALETTE_CHUNK_SIZE):
        end = min(start + PALETTE_CHUNK_SIZE, len(unique_rgb))
        chunk = unique_rgb[start:end]
        delta = chunk[:, None, :] - palette[None, :, :]
        distance_squared = np.sum(delta * delta, axis=2, dtype=np.int32)
        best_positions = np.argmin(distance_squared, axis=1)
        unique_mapped[start:end] = palette_indices[best_positions]
        unique_distances[start:end] = distance_squared[
            np.arange(end - start), best_positions
        ]

    return unique_mapped[inverse], unique_distances[inverse]

def audit(original_path: Path, output_path: Path, mapped_path: Path | None = None) -> dict[str, Any]:
    with Image.open(original_path) as source_image:
        if source_image.mode != "P":
            raise ValueError(f"Original must be indexed mode P, got {source_image.mode}")
        source = source_image.copy()
        source.load()

    with Image.open(output_path) as output_image:
        output = output_image.convert("RGB")
        output.load()

    raw_palette = source.getpalette()
    source_index_array = np.asarray(source, dtype=np.uint8)
    source_flat = source_index_array.reshape(-1)
    source_counts = np.bincount(source_flat, minlength=256)
    used_indices = np.flatnonzero(source_counts).astype(np.uint8)
    if raw_palette is None or len(raw_palette) < 768 or used_indices.size == 0:
        raise ValueError("Original has no valid used palette entries")

    palette_rgb = np.asarray(
        [raw_palette[int(index) * 3:int(index) * 3 + 3] for index in used_indices],
        dtype=np.int32,
    )
    palette = {
        int(index): tuple(int(channel) for channel in color)
        for index, color in zip(used_indices, palette_rgb)
    }

    output_rgb = np.asarray(output, dtype=np.uint8)
    output_pixels = output_rgb.reshape(-1, 3)
    mapped_indices, nearest_distances = _map_to_palette(
        output_rgb, used_indices, palette_rgb
    )
    exact_count = int(np.count_nonzero(nearest_distances == 0))
    distance_values, distance_counts = np.unique(nearest_distances, return_counts=True)
    distance_histogram = {
        str(int(distance)): int(count)
        for distance, count in zip(distance_values, distance_counts)
    }

    resized_source = source.resize(output.size, Image.Resampling.NEAREST)
    resized_indices = np.asarray(resized_source, dtype=np.uint8).reshape(-1)
    agreement = int(np.count_nonzero(resized_indices == mapped_indices))
    total = int(len(output_pixels))
    if total == 0:
        raise ValueError("Output image must contain at least one pixel")

    result: dict[str, Any] = {
        "method": {
            "paletteDistance": "squared Euclidean RGB distance",
            "tieBreak": "lowest original palette index",
            "resize": "nearest-neighbor",
            "registration": "not performed",
        },
        "original": {
            "file": original_path.name,
            "sha256": sha256(original_path),
            "mode": source.mode,
            "width": source.width,
            "height": source.height,
            "usedPalette": [
                {
                    "index": int(index),
                    "rgb": list(palette[int(index)]),
                    "hex": "#{:02X}{:02X}{:02X}".format(*palette[int(index)]),
                    "pixelCount": int(source_counts[int(index)]),
                }
                for index in used_indices
            ],
        },
        "output": {
            "file": output_path.name,
            "sha256": sha256(output_path),
            "mode": "RGB",
            "width": output.width,
            "height": output.height,
            "distinctRgbColors": int(np.unique(output_pixels, axis=0).shape[0]),
        },
        "metrics": {
            "totalPixels": total,
            "exactOriginalPalettePixels": exact_count,
            "exactOriginalPalettePercent": exact_count / total * 100,
            "nonExactPixels": total - exact_count,
            "nonExactPercent": (total - exact_count) / total * 100,
            "nearestPaletteDistanceSquaredHistogram": distance_histogram,
            "maxNearestPaletteRgbEuclideanDistance": math.sqrt(int(distance_values[-1])),
            "meanNearestPaletteRgbEuclideanDistance": sum(
                math.sqrt(int(distance)) * int(count)
                for distance, count in zip(distance_values, distance_counts)
            ) / total,
            "nearestNeighborIndexAgreementPixels": agreement,
            "nearestNeighborIndexAgreementPercent": agreement / total * 100,
            "allOriginalUsedIndicesPresentInMappedOutput": bool(
                np.array_equal(np.unique(mapped_indices), used_indices)
            ),
        },
    }

    if mapped_path is not None:
        mapped = Image.frombytes("P", output.size, mapped_indices.tobytes())
        mapped.putpalette(raw_palette)
        mapped.save(mapped_path, format="BMP")
        result["mappedOutput"] = {
            "file": mapped_path.name,
            "sha256": sha256(mapped_path),
            "mode": "P",
            "width": mapped.width,
            "height": mapped.height,
        }

    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--original", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--report", type=Path, required=True)
    parser.add_argument("--mapped-output", type=Path)
    args = parser.parse_args()

    result = audit(args.original, args.output, args.mapped_output)
    args.report.parent.mkdir(parents=True, exist_ok=True)
    args.report.write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(json.dumps(result["metrics"], ensure_ascii=False, indent=2))
    print(f"Report: {args.report}")
    if args.mapped_output:
        print(f"Mapped indexed BMP: {args.mapped_output}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
