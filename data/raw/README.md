# Raw carpet image assets

This directory is reserved for the six-design source set used by the preliminary audit.

## Current state

**The 21 BMP payloads are not yet present in this repository.** This directory contains the inventory only; no placeholder or synthetic image files have been created.

The source archive previously examined was `Gali.zip`, SHA-256:

`c6c35c05b5e2baf9d5bec1a16cc7f1e3167dff549fe81a6ef2cee72064d664fd`

The complete expected file list, dimensions, image modes, and known per-file hashes are recorded in [manifest.json](manifest.json). Six originals are indexed BMP (mode P); fifteen derivatives are RGB BMP.

## Canonical layout

When the original binary payloads are available from an existing workspace or repository artifact, preserve each basename and place it under its design folder:

- `data/raw/Golestani/`
- `data/raw/FourBag/`
- `data/raw/Anahita/`
- `data/raw/Derakhti/`
- `data/raw/Hamedan/`
- `data/raw/Heris/`

Do not create substitute images from thumbnails, reports, contact sheets, or reconstructed palette labels.

## Data-integrity rules

1. Verify each incoming file against the SHA-256 value in `manifest.json` when a hash is available; calculate and record hashes for the remaining files before ingestion.
2. Keep the six indexed originals unchanged.
3. RGB derivatives do not contain the original palette-index IDs. A nearest-colour mapping is a reconstructed label, not recovery of the original IDs.
4. Any transform on palette-index rasters must use nearest-neighbor. Blur, smoothing, and continuous interpolation are prohibited.
5. Keep all variants of one design in the same train/validation/test split.

The current workspace/repository scan did not find the image bytes. Do not mark the dataset as ingested until the actual BMP files have been committed and read back from GitHub.
