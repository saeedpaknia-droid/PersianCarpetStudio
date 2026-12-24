#!/usr/bin/env python3
"""Audit paired carpet-map datasets before model training."""
from __future__ import annotations

import argparse
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path
from typing import Any

try:
    from .prepare_dataset import DatasetError, validate_sample
except ImportError:
    from prepare_dataset import DatasetError, validate_sample


def _read_index(index_path: Path) -> dict[str, Any]:
    try:
        index = json.loads(index_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise DatasetError(f"Cannot read dataset index: {exc}") from exc
    if not isinstance(index, dict):
        raise DatasetError("Dataset index root must be an object.")
    if index.get("schemaVersion") != 1 or index.get("task") != "paired-knot-map-reconstruction":
        raise DatasetError("Unsupported dataset index schema or task.")
    if not isinstance(index.get("samples"), list):
        raise DatasetError("Dataset index samples must be an array.")
    return index


def audit(input_dir: Path, index_path: Path) -> dict[str, Any]:
    if not input_dir.is_dir():
        raise DatasetError(f"Input directory does not exist: {input_dir}")
    index = _read_index(index_path)
    seen_files: set[str] = set()
    seen_pairs: dict[str, str] = {}
    project_stats: dict[str, dict[str, Any]] = defaultdict(
        lambda: {"samples": 0, "train": 0, "validation": 0}
    )
    split_stats: dict[str, dict[str, Any]] = {
        "train": {"samples": 0, "sourceCells": 0, "targetCells": 0},
        "validation": {"samples": 0, "sourceCells": 0, "targetCells": 0},
    }
    palette_usage: Counter[int] = Counter()
    palette_sizes: Counter[int] = Counter()
    source_sizes: Counter[str] = Counter()
    target_sizes: Counter[str] = Counter()
    duplicate_pairs: list[dict[str, str]] = []
    unchanged_pairs: list[str] = []
    warnings: list[str] = []

    for item in index["samples"]:
        if not isinstance(item, dict):
            raise DatasetError("Dataset index contains a malformed sample entry.")
        filename = item.get("file")
        split = item.get("split")
        if not isinstance(filename, str) or Path(filename).name != filename:
            raise DatasetError("Dataset index contains an unsafe sample filename.")
        if filename in seen_files:
            raise DatasetError(f"Dataset index repeats sample file: {filename}")
        seen_files.add(filename)
        if split not in split_stats:
            raise DatasetError(f"Sample {filename} has an invalid split.")
        sample_path = input_dir / filename
        summary = validate_sample(sample_path)
        sample = json.loads(sample_path.read_text(encoding="utf-8"))
        project = summary["projectName"]
        if item.get("projectName") != project:
            raise DatasetError(f"Project name mismatch for {filename}.")
        project_stats[project]["samples"] += 1
        project_stats[project][split] += 1
        split_stats[split]["samples"] += 1

        source = sample["source"]
        target = sample["target"]
        split_stats[split]["sourceCells"] += source["width"] * source["height"]
        split_stats[split]["targetCells"] += target["width"] * target["height"]
        palette_sizes[summary["paletteSize"]] += 1
        source_sizes[f'{source["width"]}x{source["height"]}'] += 1
        target_sizes[f'{target["width"]}x{target["height"]}'] += 1
        palette_usage.update(source["paletteIndices"])
        palette_usage.update(target["paletteIndices"])

        if source["paletteIndices"] == target["paletteIndices"] and (
            source["width"], source["height"]
        ) == (target["width"], target["height"]):
            unchanged_pairs.append(filename)

        pair_payload = json.dumps(
            {"source": source, "target": target},
            ensure_ascii=False,
            sort_keys=True,
            separators=(",", ":"),
        ).encode("utf-8")
        pair_hash = hashlib.sha256(pair_payload).hexdigest()
        if pair_hash in seen_pairs:
            duplicate_pairs.append({
                "file": filename,
                "duplicateOf": seen_pairs[pair_hash],
            })
        else:
            seen_pairs[pair_hash] = filename

    project_count = len(project_stats)
    if not index["samples"]:
        raise DatasetError("Dataset index contains no samples.")
    if split_stats["validation"]["samples"] == 0:
        warnings.append("Validation split is empty; held-out project evaluation is unavailable.")
    if project_count < 2:
        warnings.append("At least two distinct projects are required for a project-safe validation split.")
    if len(index["samples"]) < 20:
        warnings.append("Fewer than 20 pairs are indexed; treat metrics as preliminary, not production evidence.")
    if unchanged_pairs:
        warnings.append(f"{len(unchanged_pairs)} pair(s) have identical source and target maps.")
    if duplicate_pairs:
        warnings.append(f"{len(duplicate_pairs)} duplicate source/target pair(s) were found.")

    return {
        "schemaVersion": 1,
        "task": "paired-knot-map-reconstruction-dataset-audit",
        "sampleCount": len(index["samples"]),
        "projectCount": project_count,
        "splitUnit": index.get("splitUnit"),
        "splits": split_stats,
        "projects": {name: project_stats[name] for name in sorted(project_stats)},
        "paletteSizeDistribution": dict(sorted(palette_sizes.items())),
        "paletteIndexUsage": {str(key): palette_usage[key] for key in sorted(palette_usage)},
        "sourceSizeDistribution": dict(sorted(source_sizes.items())),
        "targetSizeDistribution": dict(sorted(target_sizes.items())),
        "unchangedPairs": unchanged_pairs,
        "duplicatePairs": duplicate_pairs,
        "warnings": warnings,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input-dir", type=Path, required=True)
    parser.add_argument("--index-path", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=Path("training/prepared/dataset-audit.json"))
    args = parser.parse_args()
    try:
        report = audit(args.input_dir, args.index_path)
    except DatasetError as exc:
        parser.error(str(exc))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(json.dumps({
        "sampleCount": report["sampleCount"],
        "projectCount": report["projectCount"],
        "warnings": report["warnings"],
        "output": str(args.output),
    }, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
