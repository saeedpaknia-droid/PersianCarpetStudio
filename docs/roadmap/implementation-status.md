# Implementation status

## Implemented
- Windows WPF desktop app targeting .NET 8.
- Consistent Persian navy-and-gold desktop visual system with shared button, textbox, combo-box, list, tooltip, and focus/hover styling; coordinated project panels, scrollable tool groups, and a compact workspace status bar.
- Main workspace visual refresh: branded Persian/English header, grouped file/export/print and view/edit toolbars, wider editor side panels, dedicated palette overview with clickable exact-index swatches, and an embedded live sampled 3D relief thumbnail that refreshes after knot-map rendering.
- Matching navy/gold styling across 3D, print-preview chrome, AI reconstruction, smart-resize, resize-comparison, yarn-consumption, and stock-ledger windows; printable page surfaces intentionally remain white.
- The core `KnotGrid` enforces a shared 40-million-knot allocation ceiling before allocating its backing array; resize, conversion, and project persistence use the same limit.
- Exact RGBA palette and integer knot-grid model; converted weaving palettes are limited to 256 colors while source-image palettes preserve all exact decoded RGBA colors, and yarn profiles are validated for material name, calibration, inventory, price, and package weight.
- BMP/PNG import with exact decoded RGBA color retention.
- Bounded image import: WPF reads bitmap metadata and rejects source images above 8 million pixels before full decode and grid allocation; the validated image stream is reused for pixel extraction.
- Asynchronous preview snapshots resolve full-range palette indices directly to BGRA pixels, so source-image projects with more than 256 exact RGBA colors render without byte-index overflow or a second full-size index buffer.
- Display-only previews are bounded to 16 million pixels and 16,384 pixels per side, with UI-thread snapshot copying yielded and cancellation-checked every 1,048,576 pixels, including very wide single-row maps.
- Yarn consumption, purchase planning, and stock summaries reject non-finite arithmetic results instead of emitting infinite estimates or costs.
- Yarn stock CSV text fields neutralize spreadsheet formula prefixes (including after invisible Unicode formatting characters) while preserving numeric values as numeric cells.
- ONNX model manifests require a sibling `.onnx` filename and reject model symlinks resolving outside the package directory.
- Bounded image import: WPF reads bitmap metadata and rejects source images above 8 million pixels before full decode and grid allocation; the limit is covered by Core/Application tests.
- Deterministic median-cut conversion into a user-limited weaving palette (1–256 colors).
- Palette editing: replace selected color, add color, and remove unused colors with index/profile remapping.
- Knot pencil, flood fill, rectangular selection, selection copy/cut/paste, move, mirror, rotate, and keyboard shortcuts.
- Undo/redo for supported knot edit operations.
- Semantic regions: medallion, corner, border, motif, and custom rectangles with validation and project persistence.
- Four-corner and four-side border layouts, inner frames, duplicate, center, mirror, and coordinate editing.
- Frame-band, side-thickness, and semantic-region analysis use sparse color histograms for high or widely spaced palette indices; the interactive histogram paths stop at 512 distinct colors to avoid unbounded per-color allocations on raw photographs.
- Resize preflight color-loss accounting uses compact bitsets sized by the palette, avoiding full-grid copies and per-color hash-set allocations; map comparison and resize-quality color counts use the same compact palette-index usage strategy, with a sparse fallback for out-of-range standalone indices.
- Heuristic region suggestions using knot-by-knot corner comparison under horizontal/vertical reflections, opposite-edge color-distribution similarity, and central symmetry. These are geometry proposals, not a trained AI model.
- Multi-row border pattern tiling with configurable motif gap, row gap, selected sides, overlap validation, and atomic undo/redo.
- Nearest-neighbor resize and region-aware resize policies: PreserveAspect, FitToBounds, RepeatPattern, Independent, and RepeatAlongLongAxis for border strips; policy can be edited per region in the desktop UI.
- Smart resize preview-first workflow with side-by-side original/result, explicit Apply or Cancel, and display-only downsampling for large maps.
- Experimental AI resize workflow with original / nearest-neighbor / AI three-way preview, explicit Apply or Cancel, palette-index integrity checks, and model SHA-256 reporting. A cancellable progress window can terminate active ONNX CPU inference and stop input/output conversion without applying partial results.
- AI result preservation for original RGBA palette order, yarn material profiles, stock movements, physical-size density settings, and proportionally scaled semantic-region rectangles with review warnings.
- Non-overlapping heuristic proposals for central medallion, corner blocks, and border strips; source and mapped-target region collision checks prevent silent overwrite, including tiny regions collapsing onto the same target knot.
- Optional physical-size preservation by adjusting horizontal/vertical knot density.
- Yarn material profiles, calibration, inventory, waste, purchase amount, and cost estimation.
- Printable yarn/cost report and CSV export for Excel.
- Multi-page poster-style carpet print preview with tiled pages, page numbering, and direct print / Microsoft Print to PDF handoff.
- Project save/load, PNG/BMP export, selection/region export, and print/PDF workflow. Versioned `.pcstudio` persistence rejects files above 512 MiB, grids above 40 million knots, and more than 40 million palette entries before constructing the grid; temporary-file replacement preserves the previous project until serialization and disk flush succeed.
- Map analysis, palette usage, symmetry analysis, zoom/pan, and a lightweight WPF 3D relief preview with interactive orbit, tilt, zoom, and reset controls.
- Color analysis keeps an exact distinct-color total while capping detailed per-color rows at 512 by default; raw source images with more colors no longer allocate millions of usage objects or build an unbounded modal dialog. Yarn-profile editing and yarn estimation require a reduced 1–256 color weaving palette when the detail limit is exceeded; estimation refuses incomplete per-color data instead of returning partial totals.
- Responsive large-map preview pipeline: cancellable/coalesced rendering, UI-thread BGRA snapshot capture yielded every 1,048,576 pixels, background-thread bitmap rasterization, and display-only previews capped at 16 million pixels and 16,384 pixels per side. The full-resolution knot grid, palette indices, and export data remain unchanged.
- Secondary resize/AI comparison windows render at no more than 1 million pixels and 2,048 pixels per side; source knot grids remain full-resolution.
- WPF/WIC bitmap operations are limited to 65,535 pixels per side; full-resolution exports are written in 4,096×64 tiles to avoid a second full-map BGRA allocation.
- GitHub Codespaces verification script installs the complete Python/PyTorch/ONNX test dependencies, syntax-checks the training package, runs its unit tests, then restores/builds the .NET solution with Windows targeting and runs Core tests. Linux does not execute WPF UI or Windows packaging.
- GitHub Actions cross-platform .NET CI: Ubuntu restores/builds the Windows WPF solution with `EnableWindowsTargeting` and runs Core unit tests; a separate Windows workflow builds the self-contained win-x64 installer and portable ZIP.

- Experimental palette-index restoration CNN with a nearest-neighbor categorical prior, target-space subpixel phase decoder, and class-balanced training loss. It trains from SHA-256-verified indexed originals, exports a checksum-bound ONNX package, validates dynamic source/target/palette dimensions and PyTorch/ONNX parity with ONNX Runtime CPU, and runs from the WPF AI preview / Apply-Cancel workflow.

## Remaining before 1.0
- A production-grade AI model for semantic motif/region recognition and general carpet reconstruction, trained and independently evaluated on a large, diverse set of visually reviewed, aligned source/target pairs. An experimental palette-index restoration CNN is implemented and trained. Its latest independent synthetic test shows a small measurable gain over nearest-neighbor, but it does not yet demonstrate reliable reconstruction on real paired carpet maps.
- Broader visual regression fixtures from real carpet maps, plus Windows UI automation to verify the preview and Apply/Cancel workflow end to end.
- Texture/material realism and deeper performance profiling on large maps; basic interactive orbit, tilt, and zoom controls are implemented, and large-map preview rendering has been moved off the UI thread.
- UI automation and end-to-end testing on Windows 10 and Windows 11.
- Code signing, branded application icon, version tagging, and formal release process.
- Accessibility, localization, and final usability review.

## Latest automated verification (2026-12-24)
- Latest branch-head verification: Cross-platform .NET CI run [51643664063](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51643664063), run number 628, completed successfully on commit `a6fff6d140b5850142aef84e0082e2cfcf1dda0b`. Restore and Release build succeeded with zero warnings and zero errors; all 354 Core tests passed (354/354). Diagnostic artifact `dotnet-ci-diagnostics` (artifact ID `17792510040`) contains the build log, binary log, and TRX test report.
- Cross-platform .NET CI completed successfully on commit `80044de68f16367a93876f8b11aeaaf004b17ea3`: restore and Release build succeeded with zero warnings and zero errors; all 354 Core tests passed (354/354, zero failures). The test result is retained in GitHub Actions artifact `dotnet-ci-diagnostics` for run [51640095492](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51640095492).
- Windows Desktop Package completed successfully on commit `c33ebf440adab0b870735aea87276fba4ef64ac4`: self-contained win-x64 publish, ONNX model bundling, Inno Setup installer, portable ZIP, and SHA-256 manifest all completed. The package artifact is available from run [51639710589](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51639710589).
- The generated outer package archive was downloaded and inspected: it contains `PersianCarpetStudio-Setup-win-x64.exe`, `PersianCarpetStudio-win-x64.zip`, and `SHA256SUMS.txt`. Both inner package hashes were recomputed and matched the manifest. The portable ZIP contains the desktop executable and the checksum-verified ONNX model plus manifest.
- The package build commit and the later CI-verification commit differ only in tests and the CI workflow; application source and installer configuration are unchanged between them.
- These checks establish successful compilation, Core tests, and package creation. They do not establish interactive installation/launch on a physical Windows 10/11 machine, code-signing, UI automation, or visual regression coverage.

## Important limitations
- The current experimental ONNX model (run 51335665904) was trained on 3,072 synthetic patches from four hash-verified indexed original designs; Heris was held out for calibration and Derakhti for the independent final test. No RGB derivative or human-approved pair was used; approved pair decisions remain zero.
- On 2,097,152 independent synthetic test knots, calibrated model accuracy was 80.6146% versus 80.5785% for nearest-neighbor (about 758 additional correct indices, a 0.0361 percentage-point gain). Calibration accuracy was 78.0803% versus 78.0274%. This is a small synthetic benchmark improvement on one held-out design, not proof of meaningful real-carpet generalization.
- ONNX Runtime CPU export parity passed for two dynamic source/target shapes, with maximum absolute logit errors below 0.000008.
- The full-frame CPU inference engine enforces a limit of 2,000,000 output knots, 40,000,000 palette logits, and a 128 MiB raw logits buffer per run; tiled inference is not implemented yet.
- ONNX input preparation also rejects source maps above 8,000,000 knots before allocating its 64 MB int64 index buffer; the boundary and over-limit cases have regression tests.
- Five user-excluded derivatives remain outside all downstream pair-processing workflows; their raw files are preserved.
- Nearest-neighbor resizing and median-cut palette reduction are deterministic algorithms, not AI.
- Palette reduction may merge distinct source colors; per-color yarn profiles are reset when this happens and should be recalibrated.
- Heuristic region suggestions require visual review and can be wrong on asymmetric or unusually designed carpets.
- The 3D view is a relief preview sampled at up to approximately 160 cells along the longest side; it is not a physically accurate pile simulation.
- Large-map display previews are sampled with nearest-neighbor to at most 16 million display pixels. This is display-only; the source knot grid and full-resolution exports are preserved. Detailed profiling and viewport/tile-level rendering remain future optimization work.
- Yarn mass and cost are estimates based on user-supplied calibration, stock, and prices.
- The Windows workflow builds an Inno Setup installer EXE and a self-contained portable ZIP. The installer is not code-signed yet.


## Latest training-pipeline verification (2026-12-24)
- Python Training Pipeline Tests completed successfully on commit `f7117f92eae1d31f7991b19b92990cebee26a0f5`; syntax check, unit tests, raw asset verification/import, visual-review packaging, synthetic candidate generation, indexed-resize metrics, and the Derakhti map 4 registration audit all completed successfully. Run: [51642126108](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51642126108).
- The run uploaded the Derakhti registration diagnostics artifact `derakhti-map-04-registration-review` (artifact ID `17790878794`), visual-review package `carpet-pair-visual-review` (artifact ID `17790744178`), synthetic candidate package `synthetic-index-preserving-candidates` (artifact ID `17791700262`), and complete source archive (artifact ID `17790848732`).
- Derakhti feature registration used SIFT and RANSAC: 1,026 ratio-test matches, 647 inliers (63.06% inlier ratio), 100% original-canvas overlap, and 96.0331% palette-index agreement after warping. The overlay was generated and visually inspected; this is strong preliminary geometric evidence, but repetitive motifs and feature-match ambiguity mean it is not an independent human approval or production training-pair acceptance.
- The synthetic candidate report contains 10 resize candidates across the checked-in designs. All remain explicitly marked diagnostic-only / not approved as training pairs; synthetic resize labels are not recovered ground truth from the RGB derivatives.


## Branch integration review (2026-12-24)
- Pull request [#55](https://github.com/saeedpaknia-droid/PersianCarpetStudio/pull/55) was merged into `work/carpet-training-dataset-pipeline` as commit `5637a45943133672d52f33b8c4c5e06c60a47945`. It adds the reconstruction evaluator and tests plus the dataset audit, model, training, and evaluation scripts.
- The development branch history was then joined with `main` at `90961f9bcc005c7681c5a78da64c3cb9a1cfaada` using merge commit `cb8318e9f8e333706065c990c341c17c806009fd`, retaining the validated development tree. The only path present in main but not copied verbatim is the older `MainWindow.AiResize.cs`; its basic handler is superseded by the more complete `OnnxReconstructionCommands.cs` implementation already in the development branch, so copying it would create a duplicate event handler.
- After history synchronization, the development branch compares as 447 commits ahead and 0 behind `main`. Its working tree retains the development versions of the ONNX inference engine, service, manifest/package validators, WPF UI, workflows, and training documentation.
- The ONNX CPU output now has an additional 128 MiB raw logits-buffer cap alongside the existing 2,000,000-knot and 40,000,000-logit limits. A regression test covers the 128 MiB boundary.
- The WPF/AI integration commit passed Cross-platform .NET CI (357/357 tests) and Python Training Pipeline Tests (34/34 tests) before the additional memory-cap regression test. The memory-cap change and merge-history commit are being verified by the latest branch-head CI.
- The development branch has not been merged into `main`; the production/default branch remains unchanged. Physical Windows 10/11 UI launch, installer execution, signing, and formal release are still outstanding.


## Latest Windows package and startup verification (2026-12-24)
- Cross-platform .NET CI run [51647610552](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51647610552) passed on commit `7f7d55c9f4338b28a267291919891d13666110f2`: Release build succeeded and all 358 Core tests passed (358/358, zero failures).
- Windows Desktop Package run [51647610511](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51647610511) completed successfully on the same commit. It published the self-contained win-x64 app, bundled the checksum-verified ONNX model, smoke-launched the WPF executable on a GitHub-hosted Windows runner, built the Inno Setup installer, created the portable ZIP, generated checksums, and uploaded the artifacts.
- The smoke-launch step passed: the published WPF process remained alive during the startup test window and was then stopped by the workflow. This verifies hosted-runner startup only; it is not an interactive Windows 10/11 user-machine test.
- Package artifact `PersianCarpetStudio-Windows-x64` ID `17792947657` (129,562,603 bytes; 30-day retention) was downloaded and inspected. It contains the installer, portable ZIP, and checksum manifest.
- Verified installer SHA-256: `23dba118332d8e16758b1eb5c5f655ac118158bc301e1ad8a6d2e2288199b9db`.
- Verified portable ZIP SHA-256: `2803de78e3291cd278f8e438407f31f9d55dff7edd072b5eae1402676072172b`.
- The portable ZIP contains six entries, including `PersianCarpetStudio.Desktop.exe`, `Models/carpet-reconstruction.onnx`, and its manifest. The model SHA-256 `dcbc3ceff0450a29420253e0b49b681f00adce337c79b726c63ff8877e1fad1d` matches the manifest exactly.
- The package is unsigned. Physical Windows 10/11 installation, interactive UI automation, accessibility, and code signing remain outstanding.


## Print hardening and production-report CSV (2026-12-26)
- RLE export now enforces a 10,000,000-run ceiling before appending each run. This protects checkerboard-like large maps from unbounded list growth and provides a clear error directing the user to export a smaller region. Regression coverage verifies the limit and invalid limit values. Commit: `2c93ec247f9e7216da5c55575312d45c625e4011`; .NET push/PR and Python workflow passed: [51983949230](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51983949230), [51983953252](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51983953252), [51983953171](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51983953171).
- Added `CarpetPrintReportCsvBuilder` with a stable 19-column schema: one design-summary row followed by one row per used palette color. Numeric values use invariant culture, text fields are CSV-escaped, and calibrated yarn consumption, current stock, and purchase estimates are included only when a yarn profile exists.
- Added a designer field and a production-report CSV export action to the advanced print window. Regression tests cover quoted/comma-containing names and designers, consistent field counts, and non-finite numeric output.
- .NET Restore, Build, and Test all passed for the report CSV changes: [run 51984242232](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51984242232). The run is on the current code commit `442aff5fd3cb5db78c6bb5dc4062a7edff631f2d`.
- The print report CSV is an independent project format; it is not claimed to be byte-for-byte identical to Booria's FR3 report output. Real printer/PDF rendering and Windows UI validation remain separate release checks.


## Booria print-grid defaults aligned (2026-12-26)
- Rechecked the installed Booria 8.20 `Booria_Designer_Pro.ini` reference. Its `[CarpetPrintDefault]` section specifies `GridThin=4`, `GridThick=10`, `XGrid=10`, `YGrid=10`, independent margins `MTop=10.2`, `MBottom=5`, `MLeft=5`, `MRight=5`, X/Y density defaults of 38, and block printing enabled.
- The advanced print window already used the independently configured 10.2/5/5/5 mm margins and 10-knot major grid intervals. It previously exposed only one grid-line thickness. The UI now exposes independent minor and major line thicknesses with defaults 4 and 10, matching the INI values. The user can adjust both independently.
- .NET Build and Test passed for commit `b0a79fb65e0aa7cdf4ec997c5b1408ff4e50d26a` in the PR workflow [51984778622](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51984778622); Python syntax/unit tests passed in [51984778643](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51984778643). The push workflow's Test step also completed successfully; its post-job cleanup was still finishing at the time of this note.
- The current print UI still does not expose every Booria print setting (for example, ruler font formatting, negative grid-line mode, and all color-chip/report formatting options). This change aligns only the verified grid thickness defaults; it does not claim complete print parity.
