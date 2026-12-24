"""Palette-aware convolutional model for exact-knot carpet reconstruction."""
from __future__ import annotations

import torch
from torch import nn
from torch.nn import functional as F


class ResidualBlock(nn.Module):
    def __init__(self, channels: int) -> None:
        super().__init__()
        self.layers = nn.Sequential(
            nn.Conv2d(channels, channels, kernel_size=3, padding=1),
            nn.GELU(),
            nn.Conv2d(channels, channels, kernel_size=3, padding=1),
        )

    def forward(self, value: torch.Tensor) -> torch.Tensor:
        return value + self.layers(value)


class CarpetReconstructionNet(nn.Module):
    """Produces one score per original palette entry at every requested knot.

    Inputs follow the desktop ONNX contract:
      palette_indices: int64 [1, source_height, source_width]
      palette_rgba: float32 [1, palette_size, 4], channels normalized to [0, 1]
      target_size: int64 [1, 2], ordered as [target_height, target_width]
    Output:
      palette_logits: float32 [1, target_height, target_width, palette_size]
    """

    def __init__(self, hidden_channels: int = 32, residual_blocks: int = 3) -> None:
        super().__init__()
        if hidden_channels < 8:
            raise ValueError("hidden_channels must be at least 8")
        if residual_blocks < 1:
            raise ValueError("residual_blocks must be positive")
        self.encoder = nn.Sequential(
            nn.Conv2d(4, hidden_channels, kernel_size=5, padding=2),
            nn.GELU(),
            *[ResidualBlock(hidden_channels) for _ in range(residual_blocks)],
            nn.Conv2d(hidden_channels, hidden_channels, kernel_size=3, padding=1),
            nn.GELU(),
        )
        self.palette_projection = nn.Sequential(
            nn.Linear(4, hidden_channels),
            nn.GELU(),
            nn.Linear(hidden_channels, hidden_channels),
        )
        self.scale = hidden_channels ** -0.5

    def forward(
        self,
        palette_indices: torch.Tensor,
        palette_rgba: torch.Tensor,
        target_size: torch.Tensor,
    ) -> torch.Tensor:
        batch = palette_indices.shape[0]
        source_height = palette_indices.shape[1]
        source_width = palette_indices.shape[2]
        flat_indices = palette_indices.reshape(batch, -1)
        gather_indices = flat_indices.unsqueeze(-1).expand(-1, -1, 4)
        pixel_rgba = torch.gather(palette_rgba, 1, gather_indices)
        source_rgba = pixel_rgba.reshape(
            batch, source_height, source_width, 4
        ).permute(0, 3, 1, 2).contiguous()

        features = self.encoder(source_rgba)

        target_height = target_size[0, 0]
        target_width = target_size[0, 1]
        rows = torch.arange(target_height, dtype=features.dtype, device=features.device)
        columns = torch.arange(target_width, dtype=features.dtype, device=features.device)
        normalized_y = (rows + 0.5) * (2.0 / target_height) - 1.0
        normalized_x = (columns + 0.5) * (2.0 / target_width) - 1.0
        grid_y, grid_x = torch.meshgrid(normalized_y, normalized_x, indexing="ij")
        sampling_grid = torch.stack((grid_x, grid_y), dim=-1).unsqueeze(0)
        sampling_grid = sampling_grid.expand(batch, -1, -1, -1)
        resized_features = F.grid_sample(
            features, sampling_grid, mode="bilinear",
            padding_mode="border", align_corners=False
        )

        palette_features = self.palette_projection(palette_rgba)
        logits = torch.einsum(
            "bchw,bpc->bhwp", resized_features, palette_features
        ) * self.scale
        return logits
