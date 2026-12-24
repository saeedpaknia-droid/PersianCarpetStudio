"""Shared multi-task U-Net for palette-index carpet restoration.

Task 0: upscale a low-resolution indexed map.
Task 1: inpaint missing regions in an indexed map.
The network predicts palette indices only; it never invents RGB colors.
"""
from __future__ import annotations

import math

import torch
from torch import nn
from torch.nn import functional as F


def _groups(channels: int) -> int:
    for candidate in (8, 4, 2):
        if channels % candidate == 0:
            return candidate
    return 1


class ConvBlock(nn.Module):
    def __init__(self, in_channels: int, out_channels: int) -> None:
        super().__init__()
        groups = _groups(out_channels)
        self.layers = nn.Sequential(
            nn.Conv2d(in_channels, out_channels, 3, padding=1, bias=False),
            nn.GroupNorm(groups, out_channels),
            nn.SiLU(),
            nn.Conv2d(out_channels, out_channels, 3, padding=1, bias=False),
            nn.GroupNorm(groups, out_channels),
            nn.SiLU(),
        )
        self.projection = (
            nn.Identity() if in_channels == out_channels
            else nn.Conv2d(in_channels, out_channels, 1, bias=False)
        )

    def forward(self, value: torch.Tensor) -> torch.Tensor:
        return self.layers(value) + self.projection(value)


class MultiTaskPaletteUNet(nn.Module):
    """U-Net shared by upscaling and masked restoration tasks.

    Inputs:
      palette_indices: int64 [B,H,W], palette IDs; masked positions use any valid ID.
      palette_rgba: float32 [B,P,4], normalized palette.
      known_mask: float32 [B,H,W], 1 for observed knots and 0 for missing knots.
      target_size: int64 [1,2], requested output height and width.
      task_id: int64 [B], 0=upscale, 1=inpaint.
    Output: float logits [B,target_h,target_w,P].
    """

    UPSCALE = 0
    INPAINT = 1

    def __init__(self, base_channels: int = 32, embedding_channels: int = 8) -> None:
        super().__init__()
        if base_channels < 16 or base_channels % 8:
            raise ValueError("base_channels must be >=16 and divisible by 8")
        self.index_embedding = nn.Embedding(256, embedding_channels)
        self.task_embedding = nn.Embedding(2, 4)
        input_channels = 4 + embedding_channels + 1 + 4
        c1, c2, c3, c4 = (base_channels, base_channels * 2, base_channels * 4, base_channels * 8)
        self.enc1 = ConvBlock(input_channels, c1)
        self.enc2 = ConvBlock(c1, c2)
        self.enc3 = ConvBlock(c2, c3)
        self.bottleneck = ConvBlock(c3, c4)
        self.pool = nn.MaxPool2d(2)
        self.dec3 = ConvBlock(c4 + c3, c3)
        self.dec2 = ConvBlock(c3 + c2, c2)
        self.dec1 = ConvBlock(c2 + c1, c1)
        self.palette_encoder = nn.Sequential(
            nn.Linear(4, base_channels), nn.SiLU(),
            nn.Linear(base_channels, base_channels),
        )
        self.classifier = nn.Conv2d(c1, base_channels, 1)

    def forward(
        self,
        palette_indices: torch.Tensor,
        palette_rgba: torch.Tensor,
        known_mask: torch.Tensor,
        target_size: torch.Tensor,
        task_id: torch.Tensor,
    ) -> torch.Tensor:
        batch, height, width = palette_indices.shape
        ids = palette_indices.clamp(0, 255)
        rgba = torch.gather(
            palette_rgba, 1, ids.reshape(batch, -1).unsqueeze(-1).expand(-1, -1, 4)
        ).reshape(batch, height, width, 4).permute(0, 3, 1, 2).contiguous()
        embedded = self.index_embedding(ids).permute(0, 3, 1, 2).contiguous()
        mask = known_mask.unsqueeze(1).to(dtype=rgba.dtype)
        task = self.task_embedding(task_id.clamp(0, 1)).unsqueeze(-1).unsqueeze(-1)
        task = task.expand(-1, -1, height, width)
        value = torch.cat((rgba, embedded, mask, task), dim=1)

        e1 = self.enc1(value)
        e2 = self.enc2(self.pool(e1))
        e3 = self.enc3(self.pool(e2))
        center = self.bottleneck(self.pool(e3))

        d3 = F.interpolate(center, size=e3.shape[-2:], mode="bilinear", align_corners=False)
        d3 = self.dec3(torch.cat((d3, e3), dim=1))
        d2 = F.interpolate(d3, size=e2.shape[-2:], mode="bilinear", align_corners=False)
        d2 = self.dec2(torch.cat((d2, e2), dim=1))
        d1 = F.interpolate(d2, size=e1.shape[-2:], mode="bilinear", align_corners=False)
        d1 = self.dec1(torch.cat((d1, e1), dim=1))

        out_h, out_w = target_size[0, 0], target_size[0, 1]
        decoded = F.interpolate(d1, size=(out_h, out_w), mode="bilinear", align_corners=False)
        features = self.classifier(decoded).permute(0, 2, 3, 1).contiguous()
        palette_features = self.palette_encoder(palette_rgba)
        return torch.einsum("bhwc,bpc->bhwp", features, palette_features) / math.sqrt(features.shape[-1])
