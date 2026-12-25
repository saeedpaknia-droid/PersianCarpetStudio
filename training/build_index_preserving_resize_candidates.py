#!/usr/bin/env python3
"""Create synthetic, index-preserving resize candidates from indexed originals.

These files are controlled nearest-neighbor resizes of the original indexed
maps. They are NOT reconstructions of the RGB derivatives and are NOT approved
training pairs. Raw inputs are hash-verified and never modified.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
from typing import Any

import numpy as np
from PIL import Image


EXCLUDED_DERIVATIVE_PATHS = {
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp",
    "data/raw/Hamedan/3hamedan.bmp",
}


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def build_candidates(manifest_path: Path, repository_root: Path, output_dir: Path) -> dict[str, Any]:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    files = manifest.get("files") if isinstance(manifest, dict) else None
    if not isinstance(files, list):
        raise ValueError("manifest.files must be an array")

    originals: dict[str, dict[str, Any]] = {}
    derivatives: list[dict[str, Any]] = []
    for item in files:
        if not isinstance(item, dict):
            raise ValueError("manifest entries must be objects")
        role, design = item.get("role"), item.get("design")
        if role not in {"original", "derivative"} or not isinstance(design, str) or not design.strip():
            raise ValueError("each entry needs a supported role and non-empty design")
        # Assets intentionally omitted from the public repository (for example,
        # the private Moris archive) are metadata only and must not be processed.
        if item.get("payloadStoredInRepository", True) is False:
            continue
        if role == "original":
            if design in originals:
                raise ValueError(f"duplicate original for design {design}")
            originals[design] = item
        elif item.get("relativePath") not in EXCLUDED_DERIVATIVE_PATHS:
            derivatives.append(item)

    output_dir.mkdir(parents=True, exist_ok=True)
    records: list[dict[str, Any]] = []
    for derivative in derivatives:
        design = derivative["design"]
        if design not in originals:
            raise ValueError(f"missing original for design {design}")
        original = originals[design]
        original_path = repository_root / original["relativePath"]
        derivative_path = repository_root / derivative["relativePath"]
        for path, entry in ((original_path, original), (derivative_path, derivative)):
            if not path.is_file():
                raise FileNotFoundError(path)
            actual_hash = sha256(path)
            if actual_hash != entry.get("sha256"):
                raise ValueError(f"SHA-256 mismatch for {path}")

        with Image.open(original_path) as source:
            if source.mode != "P":
                raise ValueError(f"original must be indexed P mode: {original_path}")
            if source.size != (original["width"], original["height"]):
                raise ValueError(f"original dimensions disagree with manifest: {original_path}")
            palette = source.getpalette()
            source_indices = set(np.unique(np.asarray(source, dtype=np.uint8)).tolist())
            transparency = source.info.get("transparency")
            target_size = (int(derivative["width"]), int(derivative["height"]))
            if min(target_size) <= 0:
                raise ValueError(f"invalid derivative dimensions: {derivative_path}")
            resized = source.resize(target_size, resample=Image.Resampling.NEAREST)
            resized.putpalette(palette)
            if transparency is not None:
                resized.info["transparency"] = transparency

            safe_name = Path(derivative["fileName"]).stem.replace(" ", "_")
            relative_output = Path(design) / f"{safe_name}-synthetic-indexed-resize.bmp"
            destination = output_dir / relative_output
            destination.parent.mkdir(parents=True, exist_ok=True)
            resized.save(destination, format="BMP")

        with Image.open(destination) as written:
            if written.mode != "P" or written.size != target_size:
                raise ValueError(f"generated candidate mode or dimensions changed on save: {destination}")
            if written.getpalette() != palette:
                raise ValueError(f"generated candidate palette changed on save: {destination}")
            if not set(np.unique(np.asarray(written, dtype=np.uint8)).tolist()).issubset(source_indices):
                raise ValueError(f"generated candidate introduced palette indices: {destination}")

        records.append({
            "design": design,
            "original": original["relativePath"],
            "originalSha256": original["sha256"],
            "rgbDerivativeReference": derivative["relativePath"],
            "rgbDerivativeSha256": derivative["sha256"],
            "output": str(relative_output),
            "outputSha256": sha256(destination),
            "sourceDimensions": [original["width"], original["height"]],
            "outputDimensions": [target_size[0], target_size[1]],
            "method": "Pillow nearest-neighbor on original palette indices",
            "palettePreserved": True,
            "labelProvenance": "synthetic resize of indexed original; not recovered from RGB derivative",
            "approval": "not-a-training-pair; requires task-specific review",
        })

    result = {
        "schemaVersion": 1,
        "status": "synthetic-index-preserving-candidates-only; no training pairs approved",
        "pairCount": len(records),
        "records": records,
    }
    (output_dir / "candidate-index.json").write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, default=Path("data/raw/manifest.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--output-dir", type=Path, default=Path("synthetic-index-candidates"))
    args = parser.parse_args()
    result = build_candidates(args.manifest, args.repository_root, args.output_dir)
    print(json.dumps({"pairCount": result["pairCount"], "status": result["status"]}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
