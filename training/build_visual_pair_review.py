#!/usr/bin/env python3
"""Build a visual-review gallery for every raw derivative listed in the manifest.

This creates diagnostic previews only. It never approves pairs or creates training
samples. The dimension-scale transform is valid only for full-canvas resizes.
"""
from __future__ import annotations

import argparse
import json
import shutil
import sys
from pathlib import Path
from typing import Any

import numpy as np
from PIL import Image, ImageDraw


EXCLUDED_DERIVATIVE_PATHS = {
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_600x900_20261216_14-58-56.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000269231_2000x2800_2000x2000_20261221_16-59-45.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1000x1500_20261216_09-38-19.bmp",
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_1217x1610_20261216_14-16-12.bmp",
    "data/raw/Hamedan/3hamedan.bmp",
}

# Support both direct script execution and unittest discovery without requiring
# training/ to be installed as a Python package.
sys.path.insert(0, str(Path(__file__).resolve().parent))

from register_bitmap_pair import (
    diagnostic_images,
    dimension_scale_homography,
    map_to_palette,
    read_original,
    sha256,
)


def _thumbnail(image: Image.Image, width: int, height: int) -> Image.Image:
    copy = image.copy()
    copy.thumbnail((width, height), Image.Resampling.LANCZOS)
    canvas = Image.new("RGB", (width, height), "white")
    canvas.paste(copy.convert("RGB"), ((width-copy.width)//2, (height-copy.height)//2))
    return canvas


def _save_indexed_bmp(indices: np.ndarray, used: np.ndarray, colors: np.ndarray, path: Path) -> None:
    """Save discrete palette indices as a P-mode BMP without interpolation."""
    palette = [0] * 768
    for index, rgb in zip(used, colors):
        offset = int(index) * 3
        palette[offset:offset + 3] = [int(channel) for channel in rgb]
    image = Image.fromarray(indices.astype(np.uint8, copy=False), mode="P")
    image.putpalette(palette)
    image.save(path, format="BMP")


def _record_from_saved_artifacts(
    item: dict[str, Any],
    original_entry: dict[str, Any],
    output_dir: Path,
    safe_name: str,
    original_path: Path,
    expected_paths: dict[str, Path],
) -> dict[str, Any] | None:
    """Recover a completed pair after an interrupted gallery build."""
    record_path = expected_paths["record"]
    if record_path.is_file():
        try:
            record = json.loads(record_path.read_text(encoding="utf-8"))
            if (
                record.get("reviewAlgorithmVersion") == 2
                and record.get("derivative") == item["relativePath"]
                and all(
                    expected_paths[key].is_file()
                    for key in ("preview", "original", "mapped", "registered", "overlay", "mask", "difference")
                )
                and sha256(expected_paths["original"]) == sha256(original_path)
            ):
                return record
        except (OSError, ValueError):
            pass

    required = ("preview", "original", "mapped", "registered", "overlay", "mask", "difference")
    if not all(expected_paths[key].is_file() for key in required):
        return None
    if sha256(expected_paths["original"]) != sha256(original_path):
        return None

    try:
        with Image.open(expected_paths["original"]) as original_image:
            original_image.load()
            if original_image.mode != "P":
                return None
            width, height = original_image.size
        with Image.open(expected_paths["mask"]) as mask_image:
            overlap = np.asarray(mask_image.convert("L"), dtype=np.uint8) > 0
        with Image.open(expected_paths["difference"]) as difference_image:
            difference = np.asarray(difference_image.convert("RGB"), dtype=np.uint8)
        if overlap.shape != (height, width) or difference.shape[:2] != (height, width):
            return None
        overlap_pixels = int(np.count_nonzero(overlap))
        if overlap_pixels <= 0:
            return None
        matches = np.all(difference == np.asarray([0, 160, 0], dtype=np.uint8), axis=2)
        match_count = int(np.count_nonzero(matches & overlap))
        if match_count > overlap_pixels:
            return None
    except (OSError, ValueError):
        return None

    record = {
        "reviewAlgorithmVersion": 2,
        "design": item["design"],
        "original": original_entry["relativePath"],
        "derivative": item["relativePath"],
        "transform": "dimension-scale; assumes full-canvas resize, no crop/padding/rotation/local warp",
        "overlapPixels": overlap_pixels,
        "overlapPercentOfOriginal": overlap_pixels / (width * height) * 100,
        "overlapIndexAgreementPercent": match_count / overlap_pixels * 100,
        "preview": str(expected_paths["preview"].relative_to(output_dir)),
        "originalIndexedCopy": str(expected_paths["original"].relative_to(output_dir)),
        "nearestPaletteMappedIndexed": str(expected_paths["mapped"].relative_to(output_dir)),
        "registeredIndexed": str(expected_paths["registered"].relative_to(output_dir)),
        "overlayImage": str(expected_paths["overlay"].relative_to(output_dir)),
        "overlapMask": str(expected_paths["mask"].relative_to(output_dir)),
        "differenceImage": str(expected_paths["difference"].relative_to(output_dir)),
        "approval": "pending-human-visual-review",
    }
    record_path.write_text(json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return record


def build_review(
    manifest_path: Path, repository_root: Path, output_dir: Path,
    max_pairs: int | None = None,
) -> dict[str, Any]:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    files = manifest.get("files")
    if not isinstance(files, list):
        raise ValueError("manifest.files must be an array")
    if any(not isinstance(item, dict) for item in files):
        raise ValueError("Every manifest.files entry must be an object")
    if max_pairs is not None and max_pairs <= 0:
        raise ValueError("max_pairs must be positive when provided")

    originals: dict[str, dict[str, Any]] = {}
    derivatives: list[dict[str, Any]] = []
    for item in files:
        role = item.get("role")
        design = item.get("design")
        if role not in {"original", "derivative"}:
            raise ValueError(f"Unsupported raw asset role: {role!r}")
        if not isinstance(design, str) or not design.strip():
            raise ValueError("Every raw asset must have a non-empty design")
        # Assets intentionally omitted from the public repository (for example,
        # the private Moris archive) are metadata only and must not be processed.
        if item.get("payloadStoredInRepository", True) is False:
            continue
        if role == "original":
            if design in originals:
                raise ValueError(f"Duplicate original for design {design!r}")
            originals[design] = item
        elif item.get("relativePath") not in EXCLUDED_DERIVATIVE_PATHS:
            derivatives.append(item)

    output_dir.mkdir(parents=True, exist_ok=True)
    records: list[dict[str, Any]] = []
    processed_this_run = 0

    for item in derivatives:
        design = item.get("design")
        if design not in originals:
            raise ValueError(f"No original listed for derivative design {design!r}")
        original_entry = originals[design]
        original_path = repository_root / original_entry["relativePath"]
        derivative_path = repository_root / item["relativePath"]
        if not original_path.is_file() or not derivative_path.is_file():
            raise FileNotFoundError(f"Missing raw image for {design}: {original_path} / {derivative_path}")
        for raw_path, entry in ((original_path, original_entry), (derivative_path, item)):
            expected_hash = entry.get("sha256")
            if expected_hash and sha256(raw_path) != expected_hash:
                raise ValueError(f"SHA-256 mismatch for raw image: {raw_path}")

        safe_name = Path(item["fileName"]).stem.replace(" ", "_")
        pair_dir = output_dir / design
        pair_dir.mkdir(parents=True, exist_ok=True)
        expected_paths = {
            "preview": pair_dir / f"{safe_name}-review.png",
            "original": pair_dir / f"{safe_name}-original-indexed.bmp",
            "mapped": pair_dir / f"{safe_name}-nearest-palette-mapped-indexed.bmp",
            "registered": pair_dir / f"{safe_name}-registered-indexed.bmp",
            "overlay": pair_dir / f"{safe_name}-overlay.png",
            "mask": pair_dir / f"{safe_name}-overlap.png",
            "difference": pair_dir / f"{safe_name}-difference.png",
            "record": pair_dir / f"{safe_name}-record.json",
        }

        saved_record = _record_from_saved_artifacts(
            item, original_entry, output_dir, safe_name,
            original_path, expected_paths,
        )
        if saved_record is not None:
            records.append(saved_record)
            continue
        if max_pairs is not None and processed_this_run >= max_pairs:
            continue

        original_idx, original_rgb, used, colors = read_original(original_path)
        with Image.open(derivative_path) as image:
            derivative_rgb = np.asarray(image.convert("RGB"), dtype=np.uint8).copy()
        mapped = map_to_palette(derivative_rgb, used, colors)
        transform = dimension_scale_homography(derivative_rgb.shape[:2], original_idx.shape)
        height, width = original_idx.shape
        import cv2
        warped = cv2.warpPerspective(mapped, transform, (width, height),
                                     flags=cv2.INTER_NEAREST,
                                     borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        source_mask = np.full(mapped.shape, 255, dtype=np.uint8)
        overlap = cv2.warpPerspective(source_mask, transform, (width, height),
                                      flags=cv2.INTER_NEAREST,
                                      borderMode=cv2.BORDER_CONSTANT, borderValue=0) > 0
        count = int(overlap.sum())
        if not count:
            raise ValueError(f"No overlap for {design}/{item['fileName']}")
        agreement = float((original_idx[overlap] == warped[overlap]).mean() * 100)
        overlay, mask, difference = diagnostic_images(
            original_rgb, original_idx, warped, overlap, used, colors)

        shutil.copy2(original_path, expected_paths["original"])
        _save_indexed_bmp(mapped, used, colors, expected_paths["mapped"])
        _save_indexed_bmp(warped, used, colors, expected_paths["registered"])
        Image.fromarray(overlay, mode="RGB").save(expected_paths["overlay"])
        Image.fromarray(mask, mode="L").save(expected_paths["mask"])
        Image.fromarray(difference, mode="RGB").save(expected_paths["difference"])

        palette_rgb = np.zeros((256, 3), dtype=np.uint8)
        palette_rgb[used.astype(np.int64)] = colors.astype(np.uint8)
        warped_rgb = palette_rgb[warped]
        panels = [
            ("Original", Image.fromarray(original_rgb, "RGB")),
            ("Registered derivative (nearest index)", Image.fromarray(warped_rgb, "RGB")),
            ("Overlay", Image.fromarray(overlay, "RGB")),
            ("Index agreement (green=match, red=difference)", Image.fromarray(difference, "RGB")),
        ]
        panel_width, panel_height = 640, 760
        sheet = Image.new("RGB", (panel_width * 2, (panel_height + 36) * 2), "#eeeeee")
        draw = ImageDraw.Draw(sheet)
        for panel_index, (label, image) in enumerate(panels):
            x = (panel_index % 2) * panel_width
            y = (panel_index // 2) * (panel_height + 36)
            draw.text((x + 12, y + 10), label, fill="black")
            sheet.paste(_thumbnail(image, panel_width - 24, panel_height - 24), (x + 12, y + 36))
        sheet.save(expected_paths["preview"])

        record = {
            "reviewAlgorithmVersion": 2,
            "design": design,
            "original": original_entry["relativePath"],
            "derivative": item["relativePath"],
            "transform": "dimension-scale; assumes full-canvas resize, no crop/padding/rotation/local warp",
            "overlapPixels": count,
            "overlapPercentOfOriginal": count / (width * height) * 100,
            "overlapIndexAgreementPercent": agreement,
            "preview": str(expected_paths["preview"].relative_to(output_dir)),
            "originalIndexedCopy": str(expected_paths["original"].relative_to(output_dir)),
            "nearestPaletteMappedIndexed": str(expected_paths["mapped"].relative_to(output_dir)),
            "registeredIndexed": str(expected_paths["registered"].relative_to(output_dir)),
            "overlayImage": str(expected_paths["overlay"].relative_to(output_dir)),
            "overlapMask": str(expected_paths["mask"].relative_to(output_dir)),
            "differenceImage": str(expected_paths["difference"].relative_to(output_dir)),
            "approval": "pending-human-visual-review",
        }
        expected_paths["record"].write_text(
            json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        records.append(record)
        processed_this_run += 1

        # Persist an index as each derivative completes so the process can be resumed.
        index_path = output_dir / "review-index.json"
        index_path.write_text(json.dumps({
            "schemaVersion": 1,
            "status": "diagnostic-only; no pair approved",
            "pairCount": len(records),
            "remainingPairs": max(0, len(derivatives) - len(records)),
            "records": records,
        }, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    result = {
        "schemaVersion": 1,
        "status": "diagnostic-only; no pair approved",
        "pairCount": len(records),
        "remainingPairs": max(0, len(derivatives) - len(records)),
        "records": records,
    }
    (output_dir / "review-index.json").write_text(
        json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return result

def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, default=Path("data/raw/manifest.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--output-dir", type=Path, default=Path("visual-review"))
    parser.add_argument("--max-pairs", type=int, help="Process at most this many new pairs; completed pairs are reused.")
    args = parser.parse_args()
    result = build_review(args.manifest, args.repository_root, args.output_dir, args.max_pairs)
    print(json.dumps({
        "pairCount": result["pairCount"],
        "remainingPairs": result["remainingPairs"],
        "status": result["status"],
    }, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
