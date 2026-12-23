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
    "data/raw/Golestani/TechnoFarsh_Resize_1000076320_2000x2800_2000x2000_20261216_09-12-44.bmp",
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


def build_review(manifest_path: Path, repository_root: Path, output_dir: Path) -> dict[str, Any]:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    files = manifest.get("files")
    if not isinstance(files, list):
        raise ValueError("manifest.files must be an array")

    if any(not isinstance(item, dict) for item in files):
        raise ValueError("Every manifest.files entry must be an object")

    originals: dict[str, dict[str, Any]] = {}
    derivatives: list[dict[str, Any]] = []
    for item in files:
        role = item.get("role")
        design = item.get("design")
        if role not in {"original", "derivative"}:
            raise ValueError(f"Unsupported raw asset role: {role!r}")
        if not isinstance(design, str) or not design.strip():
            raise ValueError("Every raw asset must have a non-empty design")
        if role == "original":
            if design in originals:
                raise ValueError(f"Duplicate original for design {design!r}")
            originals[design] = item
        elif item.get("relativePath") not in EXCLUDED_DERIVATIVE_PATHS:
            derivatives.append(item)
    output_dir.mkdir(parents=True, exist_ok=True)
    records = []

    for item in derivatives:
        design = item.get("design")
        if design not in originals:
            raise ValueError(f"No original listed for derivative design {design!r}")
        original_path = repository_root / originals[design]["relativePath"]
        derivative_path = repository_root / item["relativePath"]
        if not original_path.is_file() or not derivative_path.is_file():
            raise FileNotFoundError(f"Missing raw image for {design}: {original_path} / {derivative_path}")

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

        safe_name = Path(item["fileName"]).stem.replace(" ", "_")
        pair_dir = output_dir / design
        pair_dir.mkdir(parents=True, exist_ok=True)
        preview_path = pair_dir / f"{safe_name}-review.png"
        original_copy_path = pair_dir / f"{safe_name}-original-indexed.bmp"
        mapped_path = pair_dir / f"{safe_name}-nearest-palette-mapped-indexed.bmp"
        registered_path = pair_dir / f"{safe_name}-registered-indexed.bmp"
        overlay_path = pair_dir / f"{safe_name}-overlay.png"
        mask_path = pair_dir / f"{safe_name}-overlap.png"
        diff_path = pair_dir / f"{safe_name}-difference.png"

        # Keep a byte-for-byte copy of the indexed original in the review
        # package, and preserve discrete palette IDs in both derived rasters.
        shutil.copy2(original_path, original_copy_path)
        _save_indexed_bmp(mapped, used, colors, mapped_path)
        _save_indexed_bmp(warped, used, colors, registered_path)
        Image.fromarray(overlay, mode="RGB").save(overlay_path)
        Image.fromarray(mask, mode="L").save(mask_path)
        Image.fromarray(difference, mode="RGB").save(diff_path)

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
        for index, (label, image) in enumerate(panels):
            x = (index % 2) * panel_width
            y = (index // 2) * (panel_height + 36)
            draw.text((x + 12, y + 10), label, fill="black")
            sheet.paste(_thumbnail(image, panel_width - 24, panel_height - 24), (x + 12, y + 36))
        sheet.save(preview_path)
        Image.fromarray(mask, "L").save(mask_path)
        Image.fromarray(difference, "RGB").save(diff_path)

        record = {
            "design": design,
            "original": originals[design]["relativePath"],
            "derivative": item["relativePath"],
            "transform": "dimension-scale; assumes full-canvas resize, no crop/padding/rotation/local warp",
            "overlapPixels": count,
            "overlapPercentOfOriginal": count / (width * height) * 100,
            "overlapIndexAgreementPercent": agreement,
            "preview": str(preview_path.relative_to(output_dir)),
            "originalIndexedCopy": str(original_copy_path.relative_to(output_dir)),
            "nearestPaletteMappedIndexed": str(mapped_path.relative_to(output_dir)),
            "registeredIndexed": str(registered_path.relative_to(output_dir)),
            "overlayImage": str(overlay_path.relative_to(output_dir)),
            "overlapMask": str(mask_path.relative_to(output_dir)),
            "differenceImage": str(diff_path.relative_to(output_dir)),
            "approval": "pending-human-visual-review",
        }
        records.append(record)

    result = {
        "schemaVersion": 1,
        "status": "diagnostic-only; no pair approved",
        "pairCount": len(records),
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
    args = parser.parse_args()
    result = build_review(args.manifest, args.repository_root, args.output_dir)
    print(json.dumps({"pairCount": result["pairCount"], "status": result["status"]}, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
