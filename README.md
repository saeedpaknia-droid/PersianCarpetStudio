# Persian Carpet Studio

A Windows-first workspace for designing, inspecting, editing, resizing, and exporting pixel-accurate Persian handwoven carpet maps.

> Status: project foundation. The first release is focused on a reliable desktop editor and deterministic carpet-grid operations. AI-assisted reconstruction will be added behind explicit, testable interfaces after the core editing model is stable.

## Goals

- Preserve exact knot/color data; never blur or smooth weaving maps.
- Model warp/weft density independently.
- Support region-aware resizing for medallion, corner pieces, borders, and motifs.
- Provide undo/redo and non-destructive project saving.
- Keep image processing deterministic and testable.
- Add optional AI inference without making the basic editor depend on a GPU or network.

## Technical direction

- Desktop: C# and WPF
- Runtime: .NET 8
- Core: platform-independent carpet grid, palette, and region models
- Tests: xUnit
- Future image/AI adapters: OpenCV and ONNX Runtime, introduced only when justified by implemented features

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
