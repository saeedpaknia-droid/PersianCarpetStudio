# Windows release validation checklist

This checklist is the required manual gate before publishing Persian Carpet Studio 1.0. Automated CI and hosted-runner smoke tests do not replace these checks on real Windows machines.

## Current evidence

- Cross-platform .NET Release build and 358 Core tests passed in GitHub Actions.
- Python training/evaluation suite passed 34 tests.
- The Windows packaging workflow produced a self-contained x64 installer and portable ZIP.
- The hosted Windows runner confirmed that the packaged WPF process starts and remains alive during the smoke-test window.
- Package SHA-256 values were independently recomputed and matched the generated checksum manifest.

These results do **not** prove installation, printer behavior, interactive UI behavior, accessibility, or upgrade/uninstall behavior on a user's physical PC.

## Test environment record

For each test session, record:

- Windows edition, version, build, and architecture.
- .NET runtime presence (the package is intended to be self-contained).
- Display scaling and screen resolution.
- Printer / PDF target and driver version, if tested.
- Package filename, version/commit, and SHA-256.
- Tester, date, pass/fail, and reproducible notes.

Run the matrix on both Windows 10 x64 and Windows 11 x64 before a stable release.

## Installer and lifecycle

- [ ] Verify the downloaded archive against the published SHA-256 manifest.
- [ ] Install using a standard user account; document any elevation prompt.
- [ ] Confirm the application launches from the Start menu and desktop shortcut, if provided.
- [ ] Confirm the application can be closed normally and launched again.
- [ ] Confirm no unexpected console window, crash dialog, or missing-runtime prompt appears.
- [ ] Install a newer build over an existing installation and verify user projects remain intact.
- [ ] Uninstall and verify application files are removed without deleting user-created project files.
- [ ] Reinstall and confirm the application starts cleanly.
- [ ] Repeat launch from a path containing spaces and non-ASCII characters.

## Portable package

- [ ] Extract the portable ZIP to a writable folder.
- [ ] Launch `PersianCarpetStudio.Desktop.exe` without installing the application.
- [ ] Confirm the bundled `Models/carpet-reconstruction.onnx` and JSON manifest are detected when present.
- [ ] Move the extracted folder to another path and repeat launch.
- [ ] Confirm the application reports a clear, actionable message if the optional model is missing or invalid.

## Core editing and project integrity

- [ ] Import a representative BMP and PNG; compare dimensions and exact palette/RGBA behavior.
- [ ] Exercise palette add, replace, and remove-unused operations.
- [ ] Paint knots, flood-fill, select/copy/cut/paste, move, mirror, and rotate.
- [ ] Verify Undo/Redo after each supported edit category.
- [ ] Create and edit medallion, corner, border, motif, and custom semantic regions.
- [ ] Apply border tiling and confirm overlap validation and undo behavior.
- [ ] Save a project, close the application, reopen it, and compare knot grid, palette, regions, and yarn profiles.
- [ ] Export PNG and BMP and re-import them for visual/data comparison.
- [ ] Open malformed, oversized, and unsupported input files; confirm safe rejection without data loss.
- [ ] Open a large supported map and check that zoom, pan, cancellation, and editing remain responsive.

## Resize and AI workflow

- [ ] Compare nearest-neighbor and region-aware resize outputs on representative maps.
- [ ] Open the AI three-way comparison and verify original, baseline, and model outputs are clearly distinguished.
- [ ] Cancel AI inference and confirm no project data is changed.
- [ ] Apply an AI result and verify palette order, RGBA values, yarn profiles, stock movements, density, and region geometry.
- [ ] Test invalid model manifest, hash mismatch, unsupported tensor shape, and inference cancellation.
- [ ] Confirm CPU size limits produce a clear validation message rather than an application crash.
- [ ] Record visual defects and model behavior separately; do not treat synthetic benchmark accuracy as real-carpet validation.

## Yarn, reporting, and printing

- [ ] Enter yarn calibration, inventory, waste, unit price, and package weight.
- [ ] Verify estimated consumption, purchase quantity, stock balance, and cost against a hand-calculated sample.
- [ ] Export CSV and open it in a spreadsheet; verify numeric columns and formula-safe text fields.
- [ ] Preview a multi-page poster and verify page order, overlap, margins, and page numbering.
- [ ] Print to Microsoft Print to PDF and inspect every page.
- [ ] Test at least one physical printer if printing is part of the intended release scope.

## UI, accessibility, and localization

- [ ] Inspect all primary windows at 100%, 150%, and 200% display scaling.
- [ ] Confirm dialogs and tool panels remain reachable at common laptop resolutions.
- [ ] Complete primary workflows using keyboard navigation only.
- [ ] Verify focus visibility, accessible names, tooltip clarity, and readable contrast.
- [ ] Check Persian/English text, right-to-left layout where applicable, and mixed-script filenames.
- [ ] Check long labels, validation errors, and high-DPI clipping.

## Release security and publication

- [ ] Choose and document the release version and supported Windows versions.
- [ ] Sign the installer and executable with an organization-controlled code-signing certificate.
- [ ] Verify the Authenticode signature and timestamp on a clean Windows machine.
- [ ] Publish installer, portable ZIP, and SHA-256 manifest together.
- [ ] Publish release notes including known AI limitations and minimum system requirements.
- [ ] Confirm repository CI is green for the exact release tag/commit.
- [ ] Obtain explicit maintainer approval before merging the promotion PR or publishing a stable release.

## Sign-off

A release is **not** approved until every applicable test above has a recorded result, blocking defects are resolved, and the maintainer has approved publication. Items requiring a physical Windows machine, a signing certificate, or human-reviewed carpet pairs must remain open until those resources are available.
