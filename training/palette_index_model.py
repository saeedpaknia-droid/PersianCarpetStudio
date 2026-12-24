#!/usr/bin/env python3
"""Palette-index-preserving neural model used by the ONNX reconstruction engine."""
from __future__ import annotations

import math
import numpy as np
import torch
from torch import nn
from torch.nn import functional as F


def rgba_to_first_seen_indices(rgba: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    """Match CarpetImageImporter: assign indices by first row-major RGBA occurrence."""
    pixels = np.asarray(rgba, dtype=np.uint8)
    if pixels.ndim != 3 or pixels.shape[2] != 4:
        raise ValueError("rgba must have shape [height, width, 4]")
    flat = np.ascontiguousarray(pixels).reshape(-1, 4)
    packed = flat.view(np.dtype((np.void, 4))).reshape(-1)
    _, first_positions, inverse = np.unique(packed, return_index=True, return_inverse=True)
    first_seen_order = np.argsort(first_positions)
    if len(first_seen_order) > 256:
        raise ValueError("the application supports at most 256 distinct RGBA colors")
    remap = np.empty(len(first_seen_order), dtype=np.uint8)
    remap[first_seen_order] = np.arange(len(first_seen_order), dtype=np.uint8)
    indices = remap[inverse].reshape(pixels.shape[:2])
    palette = flat[first_positions[first_seen_order]].astype(np.float32) / 255.0
    return indices, palette


class ResidualBlock(nn.Module):
    def __init__(self, channels: int) -> None:
        super().__init__()
        groups = 8 if channels % 8 == 0 else 1
        self.norm1 = nn.GroupNorm(groups, channels)
        self.conv1 = nn.Conv2d(channels, channels, kernel_size=3, padding=1)
        self.norm2 = nn.GroupNorm(groups, channels)
        self.conv2 = nn.Conv2d(channels, channels, kernel_size=3, padding=1)

    def forward(self, value: torch.Tensor) -> torch.Tensor:
        residual = value
        value = self.conv1(F.silu(self.norm1(value)))
        value = self.conv2(F.silu(self.norm2(value)))
        return F.silu(value + residual)


class PaletteIndexRestorationNet(nn.Module):
    """Predicts palette-class logits; only continuous feature maps are resized."""

    def __init__(self, channels: int = 48, residual_blocks: int = 4) -> None:
        super().__init__()
        if channels < 8:
            raise ValueError("channels must be at least 8")
        self.channels = channels
        self.nearest_neighbor_prior_strength = 3.0
        self.index_embedding = nn.Embedding(256, 8)
        self.stem = nn.Conv2d(12, channels, kernel_size=3, padding=1)
        self.blocks = nn.Sequential(*(ResidualBlock(channels) for _ in range(residual_blocks)))
        self.feature_projection = nn.Conv2d(channels, channels, kernel_size=1)
        # Decode at target resolution with explicit sub-cell phase channels.
        self.subpixel_decoder = nn.Sequential(
            nn.Conv2d(channels + 2, channels, kernel_size=1),
            nn.SiLU(),
            nn.Conv2d(channels, channels, kernel_size=3, padding=1, groups=channels),
            nn.SiLU(),
            nn.Conv2d(channels, channels, kernel_size=1),
        )
        self.palette_encoder = nn.Sequential(
            nn.Linear(4, channels), nn.SiLU(), nn.Linear(channels, channels)
        )

    @staticmethod
    def _resize_features(features: torch.Tensor, target_size: torch.Tensor) -> torch.Tensor:
        # Dynamic grid sampling resizes latent features, never discrete palette indices.
        target_height = target_size[0, 0]
        target_width = target_size[0, 1]
        y = torch.arange(target_height, device=features.device, dtype=features.dtype)
        x = torch.arange(target_width, device=features.device, dtype=features.dtype)
        yy, xx = torch.meshgrid(y, x, indexing="ij")
        grid_x = (xx + 0.5) * (2.0 / target_width.to(features.dtype)) - 1.0
        grid_y = (yy + 0.5) * (2.0 / target_height.to(features.dtype)) - 1.0
        grid = torch.stack((grid_x, grid_y), dim=-1).unsqueeze(0)
        grid = grid.expand(features.shape[0], -1, -1, -1)
        return F.grid_sample(
            features, grid, mode="bilinear", padding_mode="border", align_corners=False
        )

    def forward(
        self, palette_indices: torch.Tensor, palette_rgba: torch.Tensor, target_size: torch.Tensor
    ) -> torch.Tensor:
        batch = palette_indices.shape[0]
        source_height = palette_indices.shape[1]
        source_width = palette_indices.shape[2]
        flat_indices = palette_indices.reshape(batch, -1)
        pixel_rgba = torch.gather(
            palette_rgba, 1, flat_indices.unsqueeze(-1).expand(-1, -1, 4)
        ).reshape(batch, source_height, source_width, 4)
        pixel_rgba = pixel_rgba.permute(0, 3, 1, 2).contiguous()
        index_features = self.index_embedding(palette_indices.clamp(0, 255))
        index_features = index_features.permute(0, 3, 1, 2).contiguous()

        features = self.stem(torch.cat((pixel_rgba, index_features), dim=1))
        features = self.feature_projection(self.blocks(features))
        features = self._resize_features(features, target_size)

        # Encode each target knot's fractional position inside its source cell.
        target_height = target_size[0, 0]
        target_width = target_size[0, 1]
        # Compute fractional source-cell phase with exact integer remainder.
        # This avoids floating-point floor discrepancies between PyTorch and ONNX Runtime.
        target_y_indices = torch.arange(target_height, device=features.device, dtype=torch.long)
        target_x_indices = torch.arange(target_width, device=features.device, dtype=torch.long)
        denominator_y = 2 * target_height
        denominator_x = 2 * target_width
        numerator_y = (2 * target_y_indices + 1) * source_height - target_height
        numerator_x = (2 * target_x_indices + 1) * source_width - target_width
        phase_y = torch.remainder(numerator_y, denominator_y).to(features.dtype) / denominator_y.to(features.dtype)
        phase_x = torch.remainder(numerator_x, denominator_x).to(features.dtype) / denominator_x.to(features.dtype)
        phase_y_grid = phase_y[:, None].expand(-1, target_width)
        phase_x_grid = phase_x[None, :].expand(target_height, -1)
        phase = torch.stack(
            (phase_x_grid * 2.0 - 1.0, phase_y_grid * 2.0 - 1.0), dim=0
        ).unsqueeze(0).expand(batch, -1, -1, -1)
        features = self.subpixel_decoder(torch.cat((features, phase), dim=1))
        features = features.permute(0, 2, 3, 1).contiguous()
        palette_features = self.palette_encoder(palette_rgba)
        learned_logits = torch.einsum("bhwc,bpc->bhwp", features, palette_features)
        learned_logits = learned_logits / math.sqrt(self.channels)

        # Keep categorical nearest-neighbor reconstruction as the baseline.
        # The network learns residual corrections but never interpolates RGB labels.
        nearest_indices = F.interpolate(
            palette_indices.to(torch.float32).unsqueeze(1),
            size=(target_size[0, 0], target_size[0, 1]),
            mode="nearest",
        ).squeeze(1).to(torch.long)
        nearest_indices = nearest_indices.clamp(min=0, max=palette_rgba.shape[1] - 1)
        nearest_prior = F.one_hot(
            nearest_indices, num_classes=palette_rgba.shape[1]
        ).to(dtype=learned_logits.dtype)
        return learned_logits + (nearest_prior * self.nearest_neighbor_prior_strength)
