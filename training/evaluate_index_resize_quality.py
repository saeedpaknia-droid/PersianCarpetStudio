#!/usr/bin/env python3
"""Measure information changes when indexed carpet maps are resized.

This is a diagnostic report, not a visual approval or training-pair decision.
All raster comparisons use discrete palette indices; no RGB interpolation.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
from typing import Any

import numpy as np
from PIL import Image


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def indexed_array(path: Path) -> tuple[np.ndarray, list[int]]:
    with Image.open(path) as image:
        if image.mode != "P":
            raise ValueError(f"expected indexed P-mode BMP: {path}")
        values = np.asarray(image, dtype=np.uint8).copy()
    return values, sorted(int(v) for v in np.unique(values))


def color_statistics(values: np.ndarray, used_indices: list[int]) -> dict[str, Any]:
    total = int(values.size)
    shares: dict[str, float] = {}
    components: dict[str, int] = {}
    small_components: dict[str, int] = {}
    for index in used_indices:
        mask = np.ascontiguousarray((values == index).astype(np.uint8))
        count = int(mask.sum())
        shares[str(index)] = count / total
        # Four-connected regions; component labels are diagnostic only.
        import cv2
        component_count, _, stats, _ = cv2.connectedComponentsWithStats(mask, connectivity=4)
        areas = stats[1:component_count, cv2.CC_STAT_AREA]
        components[str(index)] = int(component_count - 1)
        small_components[str(index)] = int(np.count_nonzero(areas <= 4))
    horizontal = float(np.mean(values[:, 1:] != values[:, :-1])) if values.shape[1] > 1 else 0.0
    vertical = float(np.mean(values[1:, :] != values[:-1, :])) if values.shape[0] > 1 else 0.0
    return {
        "pixelCount": total,
        "usedPaletteIndices": used_indices,
        "colorAreaShare": shares,
        "connectedComponents4": components,
        "componentsAtMost4Pixels": small_components,
        "horizontalIndexTransitionRate": horizontal,
        "verticalIndexTransitionRate": vertical,
    }


def evaluate_candidates(candidate_index_path: Path, repository_root: Path, output_path: Path) -> dict[str, Any]:
    candidate_index = json.loads(candidate_index_path.read_text(encoding="utf-8"))
    if candidate_index.get("schemaVersion") != 1 or not isinstance(candidate_index.get("records"), list):
        raise ValueError("unsupported candidate index schema")
    reports: list[dict[str, Any]] = []
    for record in candidate_index["records"]:
        source_path = repository_root / record["original"]
        candidate_path = candidate_index_path.parent / record["output"]
        if sha256(source_path) != record["originalSha256"]:
            raise ValueError(f"original SHA-256 mismatch: {source_path}")
        if sha256(candidate_path) != record["outputSha256"]:
            raise ValueError(f"candidate SHA-256 mismatch: {candidate_path}")
        source, source_indices = indexed_array(source_path)
        candidate, candidate_indices = indexed_array(candidate_path)
        if candidate.shape != (record["outputDimensions"][1], record["outputDimensions"][0]):
            raise ValueError(f"candidate dimensions disagree with index: {candidate_path}")
        if not set(candidate_indices).issubset(source_indices):
            raise ValueError(f"candidate contains indices absent from source: {candidate_path}")
        before = color_statistics(source, source_indices)
        after = color_statistics(candidate, candidate_indices)
        all_indices = sorted(set(source_indices) | set(candidate_indices))
        area_deltas = {
            str(index): round(
                (after["colorAreaShare"].get(str(index), 0.0)
                 - before["colorAreaShare"].get(str(index), 0.0)) * 100.0, 6)
            for index in all_indices
        }
        reports.append({
            "design": record["design"],
            "original": record["original"],
            "candidate": record["output"],
            "originalSha256": record["originalSha256"],
            "candidateSha256": record["outputSha256"],
            "sourceDimensions": [int(source.shape[1]), int(source.shape[0])],
            "candidateDimensions": [int(candidate.shape[1]), int(candidate.shape[0])],
            "source": before,
            "candidate": after,
            "areaShareDeltaPercentagePoints": area_deltas,
            "maximumAbsoluteAreaShareDriftPercentagePoints": round(
                max((abs(v) for v in area_deltas.values()), default=0.0), 6),
            "connectedComponentCountDeltaByIndex": {
                key: after["connectedComponents4"].get(key, 0)
                - before["connectedComponents4"].get(key, 0)
                for key in all_indices
            },
            "smallComponentCountDeltaByIndex": {
                key: after["componentsAtMost4Pixels"].get(key, 0)
                - before["componentsAtMost4Pixels"].get(key, 0)
                for key in all_indices
            },
            "horizontalTransitionRateDelta": round(
                after["horizontalIndexTransitionRate"] - before["horizontalIndexTransitionRate"], 8),
            "verticalTransitionRateDelta": round(
                after["verticalIndexTransitionRate"] - before["verticalIndexTransitionRate"], 8),
            "interpretation": "diagnostic-only; component changes and area drift require visual review",
            "approval": "not-a-training-pair; no automatic approval",
        })
    result = {
        "schemaVersion": 1,
        "status": "diagnostic-only; no training pairs approved",
        "metricDefinitions": {
            "connectedComponents4": "number of four-connected regions per palette index",
            "componentsAtMost4Pixels": "number of regions with area no greater than four pixels",
            "areaShareDeltaPercentagePoints": "candidate minus original percentage share for each palette index",
            "transitionRate": "fraction of adjacent horizontal or vertical pixel pairs with different indices",
            "limitation": "resize metrics do not prove motif identity, registration correctness, or semantic preservation",
        },
        "pairCount": len(reports),
        "records": reports,
    }
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--candidate-index", type=Path, default=Path("synthetic-index-candidates/candidate-index.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--output", type=Path, default=Path("synthetic-index-candidates/quality-metrics.json"))
    args = parser.parse_args()
    result = evaluate_candidates(args.candidate_index, args.repository_root, args.output)
    print(json.dumps({"pairCount": result["pairCount"], "status": result["status"]}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
