#!/usr/bin/env python3
"""Audit an RGB resized carpet map against an indexed original BMP palette.

Requires Pillow: python -m pip install Pillow
The script does not train a model and does not geometrically register the maps.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from collections import Counter
from pathlib import Path
from typing import Any

from PIL import Image


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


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
    source_indices = list(source.getdata())
    used_indices = sorted(set(source_indices))
    palette = {
        index: tuple(raw_palette[index * 3:index * 3 + 3])
        for index in used_indices
    }
    if not palette:
        raise ValueError("Original has no used palette entries")

    output_pixels = list(output.getdata())
    mapped_indices: list[int] = []
    distances: Counter[int] = Counter()
    exact_count = 0

    for pixel in output_pixels:
        best_index = min(
            palette,
            key=lambda index: sum(
                (pixel[channel] - palette[index][channel]) ** 2
                for channel in range(3)
            ),
        )
        distance_squared = sum(
            (pixel[channel] - palette[best_index][channel]) ** 2
            for channel in range(3)
        )
        mapped_indices.append(best_index)
        distances[distance_squared] += 1
        if distance_squared == 0:
            exact_count += 1

    resized_source = source.resize(output.size, Image.Resampling.NEAREST)
    resized_indices = list(resized_source.getdata())
    agreement = sum(a == b for a, b in zip(resized_indices, mapped_indices))
    total = len(output_pixels)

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
                    "index": index,
                    "rgb": list(palette[index]),
                    "hex": "#{:02X}{:02X}{:02X}".format(*palette[index]),
                    "pixelCount": source_indices.count(index),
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
            "distinctRgbColors": len(set(output_pixels)),
        },
        "metrics": {
            "totalPixels": total,
            "exactOriginalPalettePixels": exact_count,
            "exactOriginalPalettePercent": exact_count / total * 100,
            "nonExactPixels": total - exact_count,
            "nonExactPercent": (total - exact_count) / total * 100,
            "nearestPaletteDistanceSquaredHistogram": {
                str(key): distances[key] for key in sorted(distances)
            },
            "maxNearestPaletteRgbEuclideanDistance": math.sqrt(max(distances)),
            "meanNearestPaletteRgbEuclideanDistance": sum(
                math.sqrt(distance) * count for distance, count in distances.items()
            ) / total,
            "nearestNeighborIndexAgreementPixels": agreement,
            "nearestNeighborIndexAgreementPercent": agreement / total * 100,
            "allOriginalUsedIndicesPresentInMappedOutput": (
                set(mapped_indices) == set(used_indices)
            ),
        },
    }

    if mapped_path is not None:
        mapped = Image.new("P", output.size)
        mapped.putdata(mapped_indices)
        flat_palette = [0] * 768
        for index, rgb in palette.items():
            flat_palette[index * 3:index * 3 + 3] = list(rgb)
        mapped.putpalette(flat_palette)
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
