#!/usr/bin/env python3
"""Validate exported PersianCarpetStudio v1 paired-map samples and create a leakage-safe index.

This prepares data only. It does not train a model or generate ONNX weights.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
from typing import Any

SCHEMA_VERSION = 1
TASK = "paired-knot-map-reconstruction"


class DatasetError(ValueError):
    pass


def _validate_map(value: Any, label: str) -> tuple[int, int, int]:
    if not isinstance(value, dict):
        raise DatasetError(f"{label} must be an object")
    width, height = value.get("width"), value.get("height")
    if not isinstance(width, int) or isinstance(width, bool) or width <= 0:
        raise DatasetError(f"{label}.width must be a positive integer")
    if not isinstance(height, int) or isinstance(height, bool) or height <= 0:
        raise DatasetError(f"{label}.height must be a positive integer")

    palette = value.get("palette")
    if not isinstance(palette, list) or not palette:
        raise DatasetError(f"{label}.palette must be a non-empty array")
    for index, color in enumerate(palette):
        if not isinstance(color, dict):
            raise DatasetError(f"{label}.palette[{index}] must be an object")
        for channel in ("red", "green", "blue", "alpha"):
            number = color.get(channel)
            if not isinstance(number, int) or isinstance(number, bool) or not 0 <= number <= 255:
                raise DatasetError(f"{label}.palette[{index}].{channel} must be an 8-bit integer")

    cells = value.get("paletteIndices")
    if not isinstance(cells, list) or len(cells) != width * height:
        raise DatasetError(f"{label}.paletteIndices length must equal width * height")
    for offset, palette_index in enumerate(cells):
        if (not isinstance(palette_index, int) or isinstance(palette_index, bool)
                or not 0 <= palette_index < len(palette)):
            raise DatasetError(f"{label}.paletteIndices[{offset}] is outside the palette")

    for density_name in ("horizontalDensity", "verticalDensity"):
        density = value.get(density_name)
        if not isinstance(density, (int, float)) or isinstance(density, bool) or density <= 0:
            raise DatasetError(f"{label}.{density_name} must be positive")

    regions = value.get("regions", [])
    if not isinstance(regions, list):
        raise DatasetError(f"{label}.regions must be an array")
    return width, height, len(palette)


def validate_sample(path: Path) -> dict[str, Any]:
    try:
        sample = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise DatasetError(f"{path}: cannot read JSON: {exc}") from exc

    if not isinstance(sample, dict):
        raise DatasetError(f"{path}: root must be an object")
    if sample.get("schemaVersion") != SCHEMA_VERSION:
        raise DatasetError(f"{path}: unsupported schemaVersion")
    if sample.get("task") != TASK:
        raise DatasetError(f"{path}: unsupported task")
    project = sample.get("projectName")
    if not isinstance(project, str) or not project.strip():
        raise DatasetError(f"{path}: projectName is required")

    source = sample.get("source")
    target = sample.get("target")
    source_width, source_height, source_colors = _validate_map(source, "source")
    target_width, target_height, target_colors = _validate_map(target, "target")
    if source.get("palette") != target.get("palette"):
        raise DatasetError(f"{path}: source and target ordered palettes differ")

    return {
        "file": path.name,
        "projectName": project.strip(),
        "sourceWidth": source_width,
        "sourceHeight": source_height,
        "targetWidth": target_width,
        "targetHeight": target_height,
        "paletteSize": source_colors,
        "sourceUsedColors": len(set(source["paletteIndices"])),
        "targetUsedColors": len(set(target["paletteIndices"])),
    }


def _validation_projects(projects: list[str], ratio: float) -> set[str]:
    if len(projects) < 2 or ratio <= 0:
        return set()
    ranked = sorted(
        projects,
        key=lambda name: hashlib.sha256(name.encode("utf-8")).hexdigest(),
    )
    count = min(len(ranked) - 1, max(1, round(len(ranked) * ratio)))
    return set(ranked[:count])


def prepare(input_dir: Path, output_dir: Path, validation_ratio: float) -> dict[str, Any]:
    if not 0 <= validation_ratio < 1:
        raise DatasetError("validation ratio must be in [0, 1)")
    if not input_dir.is_dir():
        raise DatasetError(f"input directory does not exist: {input_dir}")

    files = sorted(input_dir.glob("*.json"))
    if not files:
        raise DatasetError(f"no exported JSON samples found in {input_dir}")

    samples = [validate_sample(path) for path in files]
    projects = sorted({sample["projectName"] for sample in samples})
    validation_projects = _validation_projects(projects, validation_ratio)

    for sample in samples:
        sample["split"] = (
            "validation" if sample["projectName"] in validation_projects else "train"
        )

    output_dir.mkdir(parents=True, exist_ok=True)
    result = {
        "schemaVersion": 1,
        "task": TASK,
        "sampleCount": len(samples),
        "projectCount": len(projects),
        "trainCount": sum(item["split"] == "train" for item in samples),
        "validationCount": sum(item["split"] == "validation" for item in samples),
        "splitUnit": "projectName",
        "warning": (
            None if validation_projects else
            "Validation split is empty: export samples from at least two distinct projects."
        ),
        "samples": samples,
    }
    destination = output_dir / "dataset-index.json"
    destination.write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input-dir", type=Path, required=True,
                        help="Directory containing exported v1 training-pair JSON files")
    parser.add_argument("--output-dir", type=Path, required=True,
                        help="Directory where dataset-index.json will be written")
    parser.add_argument("--validation-ratio", type=float, default=0.2)
    args = parser.parse_args()
    try:
        result = prepare(args.input_dir, args.output_dir, args.validation_ratio)
    except DatasetError as exc:
        parser.error(str(exc))
    print(json.dumps({key: result[key] for key in (
        "sampleCount", "projectCount", "trainCount", "validationCount", "warning"
    )}, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
