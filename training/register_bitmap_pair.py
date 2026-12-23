#!/usr/bin/env python3
"""Feature-based geometric registration audit for indexed carpet originals and RGB derivatives.

Requires: Pillow, NumPy, OpenCV (opencv-python).
Maps output RGB pixels to the nearest used original palette index, estimates an
output-to-original homography from SIFT/ORB features, warps indices with nearest
neighbor, and reports overlap-only index agreement plus a confusion matrix.

This is an audit aid, not proof of correct registration. Repetitive carpet motifs
can produce ambiguous feature matches; always inspect the inlier count, ratio,
warped preview, and overlap mask before trusting the score.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from collections import Counter
from pathlib import Path

import cv2
import numpy as np
from PIL import Image


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def read_original(path: Path):
    with Image.open(path) as im:
        if im.mode != "P":
            raise ValueError(f"Original must be indexed mode P, got {im.mode}")
        idx = np.asarray(im, dtype=np.uint8).copy()
        rgb = np.asarray(im.convert("RGB"), dtype=np.uint8).copy()
        pal = im.getpalette()
    used = np.unique(idx)
    colors = np.array([pal[int(i)*3:int(i)*3+3] for i in used], dtype=np.int16)
    return idx, rgb, used, colors


def map_to_palette(rgb: np.ndarray, used: np.ndarray, colors: np.ndarray):
    # A resized bitmap often contains only a few dozen distinct RGB values even
    # when it has millions of pixels. Map each unique color once, then expand
    # through its inverse index. This avoids repeating the palette search for
    # every pixel while keeping large photographic inputs bounded in memory.
    pixels = np.asarray(rgb, dtype=np.uint8).reshape(-1, 3)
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
    palette = colors.astype(np.int32, copy=False)
    unique_mapped = np.empty(len(unique_rgb), dtype=np.uint8)
    for start in range(0, len(unique_rgb), 8_192):
        chunk = unique_rgb[start:start + 8_192]
        delta = chunk[:, None, :] - palette[None, :, :]
        distance_squared = np.sum(delta * delta, axis=2, dtype=np.int32)
        unique_mapped[start:start + len(chunk)] = used[np.argmin(distance_squared, axis=1)]
    return unique_mapped[inverse].reshape(rgb.shape[:2])


def detect_features(gray: np.ndarray, max_dimension: int = 1200):
    # Detect on a bounded grayscale image for predictable memory/runtime, then
    # map keypoint coordinates back to the native image canvas.
    h, w = gray.shape
    scale = min(1.0, max_dimension / float(max(h, w)))
    if scale < 1.0:
        small = cv2.resize(
            gray, (max(1, round(w * scale)), max(1, round(h * scale))),
            interpolation=cv2.INTER_AREA
        )
    else:
        small = gray
    if hasattr(cv2, "SIFT_create"):
        detector = cv2.SIFT_create(nfeatures=12000)
        norm = cv2.NORM_L2
        method = "SIFT"
    else:
        detector = cv2.ORB_create(nfeatures=16000, scaleFactor=1.2, nlevels=8)
        norm = cv2.NORM_HAMMING
        method = "ORB"
    keypoints, descriptors = detector.detectAndCompute(small, None)
    if scale < 1.0 and keypoints:
        keypoints = [
            cv2.KeyPoint(k.pt[0] / scale, k.pt[1] / scale, k.size / scale,
                         k.angle, k.response, k.octave, k.class_id)
            for k in keypoints
        ]
    return method, keypoints, descriptors, norm


def dimension_scale_homography(output_shape: tuple[int, int],
                               original_shape: tuple[int, int]) -> np.ndarray:
    """Map output pixel coordinates to an original full-canvas resize.

    Uses center-aligned pixel coordinates. Only valid when output is a resize of
    the complete original canvas, without crop, padding, rotation, or local warp.
    """
    output_h, output_w = output_shape
    original_h, original_w = original_shape
    if min(output_h, output_w, original_h, original_w) <= 0:
        raise ValueError("Image dimensions must be positive")
    sx = original_w / float(output_w)
    sy = original_h / float(output_h)
    return np.array([
        [sx, 0.0, (sx - 1.0) / 2.0],
        [0.0, sy, (sy - 1.0) / 2.0],
        [0.0, 0.0, 1.0],
    ], dtype=np.float64)


def register(original_rgb: np.ndarray, output_rgb: np.ndarray, ratio: float, min_matches: int,
             feature_max_dimension: int):
    # Resize only for feature extraction if an image is exceptionally large;
    # coordinates are mapped back to each image's native canvas.
    og = cv2.cvtColor(original_rgb, cv2.COLOR_RGB2GRAY)
    tg = cv2.cvtColor(output_rgb, cv2.COLOR_RGB2GRAY)
    method, ko, do, norm = detect_features(og, feature_max_dimension)
    _, kt, dt, _ = detect_features(tg, feature_max_dimension)
    if do is None or dt is None or len(ko) < 4 or len(kt) < 4:
        raise RuntimeError("Not enough detectable features for registration")
    matcher = cv2.BFMatcher(norm)
    pairs = matcher.knnMatch(dt, do, k=2)  # output -> original
    good = [pair[0] for pair in pairs if len(pair) >= 2 and pair[0].distance < ratio * pair[1].distance]
    if len(good) < min_matches:
        raise RuntimeError(f"Only {len(good)} ratio-test matches; need {min_matches}")
    src = np.float32([kt[m.queryIdx].pt for m in good]).reshape(-1, 1, 2)
    dst = np.float32([ko[m.trainIdx].pt for m in good]).reshape(-1, 1, 2)
    H, inlier_mask = cv2.findHomography(src, dst, cv2.RANSAC, 4.0)
    if H is None or inlier_mask is None:
        raise RuntimeError("Homography estimation failed")
    inliers = int(inlier_mask.sum())
    if inliers < 8:
        raise RuntimeError(f"Only {inliers} geometric inliers; registration rejected")
    return H, {"featureMethod": method, "keypointsOriginal": len(ko),
               "keypointsOutput": len(kt), "ratioTestMatches": len(good),
               "ransacInliers": inliers, "inlierRatio": inliers / len(good)}


def diagnostic_images(original_rgb: np.ndarray, original_idx: np.ndarray,
                      warped_idx: np.ndarray, overlap: np.ndarray,
                      used: np.ndarray, colors: np.ndarray):
    """Build visual audit images; palette indices remain discrete throughout."""
    palette = np.zeros((256, 3), dtype=np.uint8)
    for index, rgb in zip(used, colors):
        palette[int(index)] = np.asarray(rgb, dtype=np.uint8)
    warped_rgb = palette[warped_idx]
    overlay = original_rgb.copy()
    if np.any(overlap):
        blended = cv2.addWeighted(original_rgb, 0.5, warped_rgb, 0.5, 0)
        overlay[overlap] = blended[overlap]
    overlap_mask = (overlap.astype(np.uint8) * 255)
    difference = np.zeros((*original_idx.shape, 3), dtype=np.uint8)
    difference[:] = (32, 32, 32)  # outside overlap
    same = overlap & (original_idx == warped_idx)
    different = overlap & (original_idx != warped_idx)
    difference[same] = (0, 160, 0)
    difference[different] = (220, 32, 32)
    return overlay, overlap_mask, difference


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--original", type=Path, required=True)
    ap.add_argument("--output", type=Path, required=True)
    ap.add_argument("--report", type=Path, required=True)
    ap.add_argument("--warped-output", type=Path)
    ap.add_argument("--overlay-output", type=Path, help="Optional RGB overlay for visual review")
    ap.add_argument("--overlap-mask-output", type=Path, help="Optional 8-bit overlap mask")
    ap.add_argument("--difference-output", type=Path, help="Optional index-agreement diagnostic image")
    ap.add_argument("--ratio", type=float, default=0.75)
    ap.add_argument("--min-matches", type=int, default=12)
    ap.add_argument("--feature-max-dimension", type=int, default=1200,
                    help="Maximum grayscale dimension for feature detection (default: 1200)")
    ap.add_argument("--transform-mode",
                    choices=("feature-homography", "dimension-scale"),
                    default="feature-homography",
                    help=("Registration transform. dimension-scale assumes output is a "
                          "full-canvas resize with no crop, padding, rotation, or local warp."))
    args = ap.parse_args()
    if args.feature_max_dimension < 256:
        ap.error("--feature-max-dimension must be at least 256")

    original_idx, original_rgb, used, colors = read_original(args.original)
    with Image.open(args.output) as im:
        output_rgb = np.asarray(im.convert("RGB"), dtype=np.uint8).copy()
    output_idx = map_to_palette(output_rgb, used, colors)
    if args.transform_mode == "feature-homography":
        H, fit = register(original_rgb, output_rgb, args.ratio, args.min_matches,
                          args.feature_max_dimension)
    else:
        H = dimension_scale_homography(output_rgb.shape[:2], original_idx.shape)
        fit = {
            "transformModel": "dimension-derived center-aligned axis scale",
            "scaleX": float(H[0, 0]),
            "scaleY": float(H[1, 1]),
            "featureMatchingUsed": False,
            "transformAssumption": (
                "output is a full-canvas resize of original; no crop, padding, "
                "rotation, or local deformation"
            ),
        }

    h, w = original_idx.shape
    warped_idx = cv2.warpPerspective(output_idx, H, (w, h),
                                     flags=cv2.INTER_NEAREST,
                                     borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    source_mask = np.ones(output_idx.shape, dtype=np.uint8) * 255
    overlap = cv2.warpPerspective(source_mask, H, (w, h),
                                  flags=cv2.INTER_NEAREST,
                                  borderMode=cv2.BORDER_CONSTANT, borderValue=0) > 0
    count = int(overlap.sum())
    if count == 0:
        raise RuntimeError("Estimated transform has no overlap with original canvas")
    a = original_idx[overlap].astype(np.int64)
    b = warped_idx[overlap].astype(np.int64)
    agree = int((a == b).sum())
    labels = sorted(int(x) for x in used)
    # Count the discrete index-pair frequencies in one pass. This is exactly
    # equivalent to the nested equality counts above, but avoids scanning the
    # full overlap image once for every palette-index pair.
    pair_counts = np.bincount(
        a.astype(np.int64) * 256 + b.astype(np.int64), minlength=256 * 256
    ).reshape(256, 256)
    matrix = [[int(pair_counts[i, j]) for j in labels] for i in labels]

    report = {
        "status": ("feature-homography estimate; visual review required"
                   if args.transform_mode == "feature-homography"
                   else "dimension-scale estimate; visual review required; full-canvas resize assumption"),
        "original": {"file": args.original.name, "sha256": sha256(args.original),
                     "width": int(w), "height": int(h), "usedPaletteIndices": labels},
        "output": {"file": args.output.name, "sha256": sha256(args.output),
                   "width": int(output_rgb.shape[1]), "height": int(output_rgb.shape[0])},
        "registration": {
            **fit,
            "transformMode": args.transform_mode,
            "homographyOutputToOriginal": H.tolist(),
            **({
                "ransacReprojectionThresholdPx": 4.0,
                "featureMaxDimension": args.feature_max_dimension,
            } if args.transform_mode == "feature-homography" else {}),
        },
        "overlap": {"pixels": count, "percentOfOriginalCanvas": count/(w*h)*100},
        "metrics": {"overlapIndexAgreementPixels": agree,
                    "overlapIndexAgreementPercent": agree/count*100,
                    "confusionMatrixLabels": labels,
                    "confusionMatrixRowsOriginalColsRegisteredOutput": matrix},
        "limitations": [
            "Feature matching may be ambiguous on repetitive carpet motifs.",
            "A high inlier ratio does not guarantee correct motif alignment.",
            "Dimension-scale mode is valid only for a full-canvas resize with no crop, padding, rotation, or local deformation.",
            "Inspect the warped output and overlap mask before accepting metrics.",
            "No blur, smoothing, or palette-index interpolation is performed."
        ]
    }
    if args.overlay_output or args.overlap_mask_output or args.difference_output:
        overlay, overlap_mask, difference = diagnostic_images(
            original_rgb, original_idx, warped_idx, overlap, used, colors)
        for path in (args.overlay_output, args.overlap_mask_output, args.difference_output):
            if path is not None:
                path.parent.mkdir(parents=True, exist_ok=True)
        if args.overlay_output:
            Image.fromarray(overlay, mode="RGB").save(args.overlay_output)
            report["overlayOutput"] = {"file": args.overlay_output.name,
                                       "sha256": sha256(args.overlay_output)}
        if args.overlap_mask_output:
            Image.fromarray(overlap_mask, mode="L").save(args.overlap_mask_output)
            report["overlapMaskOutput"] = {"file": args.overlap_mask_output.name,
                                           "sha256": sha256(args.overlap_mask_output)}
        if args.difference_output:
            Image.fromarray(difference, mode="RGB").save(args.difference_output)
            report["differenceOutput"] = {"file": args.difference_output.name,
                                          "sha256": sha256(args.difference_output)}

    if args.warped_output:
        out = Image.fromarray(warped_idx, mode="P")
        flat = [0] * 768
        for ix, rgb in zip(used, colors):
            flat[int(ix)*3:int(ix)*3+3] = [int(c) for c in rgb]
        out.putpalette(flat)
        out.save(args.warped_output, format="BMP")
        report["warpedOutput"] = {"file": args.warped_output.name,
                                  "sha256": sha256(args.warped_output)}
    args.report.parent.mkdir(parents=True, exist_ok=True)
    args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n",
                           encoding="utf-8")
    print(json.dumps({"registration": fit, "overlap": report["overlap"],
                      "metrics": report["metrics"]}, ensure_ascii=False, indent=2))
    print(f"Report: {args.report}")


if __name__ == "__main__":
    main()
