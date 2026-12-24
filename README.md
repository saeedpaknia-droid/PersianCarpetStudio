# Persian Carpet Studio

A Windows-first workspace for designing, inspecting, editing, resizing, and exporting pixel-accurate Persian handwoven carpet maps.

> Status: active development. The WPF editor includes BMP/PNG import, indexed knot editing, palette editing, multi-row border tiling, semantic region tools, heuristic region suggestions, region-aware resizing, yarn/stock estimates, CSV and print/PDF reports, image export, and a lightweight 3D relief preview. An experimental self-supervised ONNX reconstruction model is available as a GitHub Actions artifact; it is not a production-quality general carpet model. The Windows installer is not code-signed.

## Goals

- Preserve exact knot/color data; never blur or smooth weaving maps.
- Model warp/weft density independently.
- Support region-aware resizing for medallion, corner pieces, borders, and motifs.
- Provide undo/redo and non-destructive project saving.
- Keep image processing deterministic and testable.
- Keep experimental AI inference optional; the basic editor must work without a GPU, network connection, or model weights.

## Technical direction

- Desktop: C# and WPF
- Runtime: .NET 8
- Core: platform-independent carpet grid, palette, and region models
- Tests: xUnit
- AI inference: optional ONNX Runtime CPU adapter; Python/PyTorch training and evaluation tools are separate from the desktop runtime

## Solution layout

```
src/
  PersianCarpetStudio.Core/
  PersianCarpetStudio.Application/
  PersianCarpetStudio.Desktop/
tests/
  PersianCarpetStudio.Core.Tests/
docs/
  architecture/
  roadmap/
models/
.github/workflows/
```

## Build on Windows

Install the .NET 8 SDK, then run:

```powershell
dotnet restore PersianCarpetStudio.sln
dotnet build PersianCarpetStudio.sln -c Release
dotnet test tests/PersianCarpetStudio.Core.Tests/PersianCarpetStudio.Core.Tests.csproj -c Release
dotnet run --project src/PersianCarpetStudio.Desktop
```

## Run checks in GitHub Codespaces

Open a Codespace from the `work/carpet-training-dataset-pipeline` branch, then run this from the repository root:

```bash
bash training/run_codespaces_checks.sh
```

The script creates or reuses `.venv`, installs the Python, PyTorch CPU, and ONNX test dependencies, compiles all training Python modules, runs the complete Python unit-test suite, restores and builds the .NET solution with Windows targeting enabled, and runs the .NET Core tests. It does not launch the WPF desktop UI: runtime, printing, installer, and visual checks still require Windows. A successful Linux cross-build is not a substitute for a Windows release verification.

## Implemented desktop capabilities

- Open BMP and PNG images up to 8 million pixels, retain exact decoded RGBA colors, then convert photographs into a bounded-color knot map (1–256 palette colors) using deterministic median-cut quantization. The core knot grid rejects maps above 40 million knots before allocating its backing array.
- Edit palette colors, add colors, safely remove unused entries, paint individual knots, and flood-fill connected color regions with atomic undo/redo.
- Select rectangular regions, copy/cut/paste or move them one knot at a time with Alt+Arrow. Ctrl+C/X/V and Ctrl+Z/Y provide shortcuts. These operations preserve palette indices and support Undo/Redo.
- Undo and redo knot edits.
- Zoom with the mouse wheel and scroll large maps.
- Resize the knot grid using nearest-neighbor sampling without color blending; optionally preserve the physical carpet dimensions by updating horizontal/vertical density.
- Save and reopen versioned .pcstudio project files.
- Export PNG/BMP and print through a selected Windows printer (including Microsoft Print to PDF).
- Analyze knot totals, palette usage, approximate physical dimensions, and exact horizontal/vertical symmetry.
- Suggest medallion, corner, and border regions using transparent heuristic scores; these are proposals, not trained AI recognition.
- Tile a selected motif along multiple border rows and selected sides with one-step undo/redo.
- Open a lightweight WPF 3D relief preview sampled to keep large maps responsive.
- Estimate yarn, inventory requirements, and costs from user-calibrated grams per 1,000 knots; export CSV or print/PDF.

See [implementation status](docs/roadmap/implementation-status.md) and the [user guide](docs/user-guide.md) for what is and is not complete.

Before a stable Windows release, complete the [Windows release validation checklist](docs/qa/windows-release-validation-checklist.md), including physical-device installation, UI, printing, and security sign-off.

## Experimental AI reconstruction

The optional **Experimental AI resize (ONNX)** command compares the original map, a nearest-neighbor baseline, and the model result before the user chooses Apply or Cancel. It preserves the exact source palette order and RGBA values; it does not blend colors.

The Windows package workflow automatically downloads the latest successful training artifact from the same branch, verifies the ONNX SHA-256 against its manifest, and bundles the model under `Models/` in both the installer and portable ZIP when an artifact is available. The application then detects the bundled model automatically. When a package has no bundled model, open the repository's [Actions](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions), select a successful **Train experimental palette-index ONNX model** run, and download the `experimental-carpet-reconstruction-onnx` artifact. Extract the archive without separating the ONNX file from its JSON manifest, then select that manifest in the desktop app. The application validates the model SHA-256 and ONNX tensor contract before CPU inference.

**Quality limitation:** the current baseline used synthetic downsampling of six SHA-256-verified indexed originals: four projects for training, one separate calibration project, and one independent held-out test project. Its independent synthetic test improved over nearest-neighbor by only 0.0361 percentage points on one held-out design. No human-approved source/target pair was used. This result is not evidence of reliable reconstruction for arbitrary real carpets. A larger, diverse, visually reviewed and correctly aligned dataset is required before calling the AI feature production-ready. See [model details and metrics](models/README.md).

The current full-frame CPU inference limit is 2,000,000 output knots and 40,000,000 palette logits. Tiled inference is not implemented.

## Windows package

The Windows Desktop Package workflow publishes a self-contained win-x64 build, creates an Inno Setup installer, and also uploads a portable ZIP. Download PersianCarpetStudio-Setup-win-x64.exe to install, or extract PersianCarpetStudio-win-x64.zip and launch PersianCarpetStudio.Desktop.exe. The installer is not code-signed yet.

## Roadmap

1. **0.1 — Foundation:** solution structure, domain model, validation, CI.
2. **0.2 — Grid and palette:** knot grid, palette management, import inspection.
3. **0.3 — Editor:** zoom/pan, selection, pixel-accurate editing.
4. **0.4 — Projects:** save/open, undo/redo, autosave.
5. **0.5 — Resizing:** independent horizontal/vertical density and region policies.
6. **0.6 — Analysis:** region and motif detection tools.
7. **0.7 — AI-assisted reconstruction:** optional ONNX-based workflows.
8. **0.8 — Export:** print layouts and PDF/image export.
9. **1.0 — Stable release:** performance, accessibility, packaging, documentation.

## Project principles

- No destructive transformation without an explicit user action.
- No interpolation that invents intermediate colors in pixel-accurate modes.
- Keep source images and original knot data recoverable.
- Every core operation should have automated tests.
