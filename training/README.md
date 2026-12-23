# PersianCarpetStudio model training data

The application exports lossless paired maps using schema version 1 and task
`paired-knot-map-reconstruction`. Each pair must use the same ordered RGBA
palette in both source and target maps. Cell values are zero-based palette
indices, not interpolated RGB pixels.

## Prepare and validate exported samples

1. In the Windows application, export source/target training pairs from the
   AI training-data command.
2. Copy the exported JSON files into one directory, for example
   `training/samples/`.
3. Run:

```bash
python training/prepare_dataset.py --input-dir training/samples --output-dir training/prepared
```

The tool validates dimensions, palette channels, every palette index, density,
schema version, task, and source/target palette identity. It writes
`dataset-index.json` and creates deterministic train/validation splits by
`projectName`, so maps from one carpet project cannot leak across both splits.

Run its tests from the repository root:

```bash
python -m unittest discover -s training/tests -v
```

## Audit an indexed original against a resized RGB bitmap

For a separate image-pair audit (not a training-data exporter), install Pillow:

```bash
python -m pip install Pillow
```

Then run:

```bash
python training/audit_bitmap_pair.py --original "original.bmp" --output "resized.bmp" --report "audit.json" --mapped-output "mapped-indexed.bmp"
```

The original must be an indexed BMP (P mode). The script maps each output RGB
pixel to the nearest used original palette color by squared Euclidean RGB
distance, writes a JSON report, and optionally writes a derived indexed BMP.
Its nearest-neighbor index-agreement metric is a same-canvas comparison only;
it does not perform geometric registration. Keep the raw inputs unchanged.

## Data requirements before training

Do not train from a handful of nearly identical crops. Collect varied,
correctly paired maps across different carpet styles, medallions, borders,
motifs, densities, palette sizes, and resize ratios. Keep every source and
target pair aligned in design intent and use an identical ordered palette.
Keep held-out carpet projects for validation and final evaluation.

The supervised-pair preparation tool does not invent pairs, synthesize labels,
or claim model quality. A separate experimental self-supervised baseline is now
available; see the section below. It uses only hash-verified indexed originals
and does not consume RGB derivatives or imply that any raw pair is approved.

## Estimate geometric alignment before comparing indices

For a separate feature-based registration estimate (not a training-data exporter),
install OpenCV and NumPy in addition to Pillow:

```bash
python -m pip install Pillow numpy opencv-python
python training/register_bitmap_pair.py --original "original.bmp" --output "resized.bmp" --report "registration.json" --warped-output "registered-indexed.bmp" --overlay-output "overlay.png" --overlap-mask-output "overlap-mask.png" --difference-output "index-difference.png"
```

The tool maps RGB pixels to the original palette, estimates an output-to-original
homography with SIFT (or ORB when SIFT is unavailable), and reports overlap-only
index agreement and a palette-index confusion matrix. It can also write an indexed
registered BMP, an RGB overlay, an 8-bit overlap mask, and a diagnostic image
(green = matching index, red = different index, dark gray = outside overlap).
It uses nearest-neighbor warping for discrete indices; it does not interpolate
palette indices. Diagnostic colors are only for visual review and do not alter
source or registered palette-index data.

**Important:** repeated carpet motifs can confuse feature matching. Treat the
homography and score as provisional until the registered output is visually
checked. A high inlier ratio is not by itself proof of correct motif alignment.

When the derivative is known to be a full-canvas resize of the original (no
cropping, padding, rotation, or local deformation), you can instead select a
dimension-derived, center-aligned scale transform:

```bash
python training/register_bitmap_pair.py --original "original.bmp" --output "resized.bmp" --report "registration.json" --warped-output "registered-indexed.bmp" --overlay-output "overlay.png" --overlap-mask-output "overlap-mask.png" --difference-output "index-difference.png" --transform-mode dimension-scale
```

This mode derives horizontal and vertical scale from the two images' dimensions
and does not use feature matching. It is not safe for cropped or padded images.
The default remains `feature-homography`; inspect the registered image and
diagnostic outputs before accepting either estimate.

## Build a visual review package for repository raw pairs

After the raw BMP files are present, create a diagnostic-only review gallery:

```bash
python training/build_visual_pair_review.py --manifest data/raw/manifest.json --repository-root . --output-dir visual-review
```

The package contains, for every non-excluded manifest derivative, a byte-for-byte copy
of the indexed original BMP, a nearest-palette-mapped indexed BMP, a
nearest-neighbor registered indexed BMP, a four-panel visual preview, a
separate RGB overlay, an overlap mask, an index-agreement diagnostic image,
and a JSON index with relative paths. The two derived indexed BMPs retain
discrete palette indices; the RGB-to-palette mapping is reconstructed and is
not proof of the original labels. The transform is dimension-derived and is
valid only for a full-canvas resize (no crop, padding, rotation, or local
deformation). This gallery is an aid for human inspection; it does not approve
any pair or create training samples. The GitHub Actions workflow publishes the
generated folder as the `carpet-pair-visual-review` artifact after the
raw-image import/readback step succeeds.

## Record an explicit human pair decision

After visually inspecting a candidate, record a decision against the exact
raw image hashes from the manifest:

```bash
python training/record_pair_decision.py \
  --design "FourBag" \
  --derivative "4bag945.bmp" \
  --decision approved \
  --reviewer "your-reviewer-id" \
  --rationale "Visually checked motif, border, and full-canvas alignment."
```

Use `rejected` or `needs-review` when appropriate. Existing decisions are
not silently overwritten; use `--replace` only when intentionally revising
a previous human decision. The tool verifies both files against manifest
SHA-256 values and stores those hashes with the decision. It does not infer
approval from palette agreement or geometric metrics. Keep the decision file
under `data/curation/pair-decisions.json` in version control after review.

## Build synthetic index-preserving resize candidates

The raw-pair workflow can create a separate candidate for each RGB derivative:

```bash
python training/build_index_preserving_resize_candidates.py --manifest data/raw/manifest.json --repository-root . --output-dir synthetic-index-candidates
```

Each output is made by resizing its design's indexed original (P-mode BMP)
to the derivative's dimensions with nearest-neighbor sampling. The following user-excluded derivatives are omitted from visual review, synthetic candidate generation, and quality metrics: Golestani 2000x2000, Golestani 600x900, Golestani 1000x1500, Golestani 1217x1610, and Hamedan 3. Their raw BMP files remain preserved unchanged in the archive and manifest, but are not processed by these steps. The builder
verifies the raw original and derivative SHA-256 values before processing, then
checks the saved candidate's P mode, dimensions, palette equality, and that no
new palette indices were introduced. It writes `candidate-index.json` with
source hashes and output hashes. These are **synthetic index-preserving resize
candidates**, not labels recovered from the RGB derivative and not approved
training pairs. Human review and explicit pair decisions remain required.
The GitHub Actions workflow publishes them as the
`synthetic-index-preserving-candidates` artifact.


## Measure indexed resize information changes

After generating synthetic candidates, run the diagnostic metrics tool:

```bash
python training/evaluate_index_resize_quality.py \
  --candidate-index synthetic-index-candidates/candidate-index.json \
  --repository-root . \
  --output synthetic-index-candidates/quality-metrics.json
```

The report compares each indexed original with its nearest-neighbor resized candidate.
It records per-index area-share drift, four-connected component counts, counts of
components no larger than four pixels, and horizontal/vertical index-transition
rates. Input and output SHA-256 values are checked before analysis. The report
is diagnostic only: resizing can legitimately change component topology and
small details, and these metrics cannot prove motif identity or semantic
preservation. They never approve a training pair. Human visual review and an
explicit curation decision remain mandatory. GitHub Actions includes this
report in the `synthetic-index-preserving-candidates` artifact.


## Experimental ONNX model

The workflow `.github/workflows/train-palette-index-model.yml` trains a palette-index restoration CNN from the six hash-verified indexed original maps in `data/raw/manifest.json`. It keeps one entire carpet design for validation. Each training sample is produced by nearest-neighbor downsampling of an original indexed crop; the original crop is the target. Palette indices are remapped by first-seen RGBA order to match the WPF image importer.

It exports an ONNX file and checksum-bound manifest, then checks the graph, runs ONNX Runtime CPU inference at multiple source sizes, target sizes, and palette sizes, and compares ONNX output numerically with PyTorch. The workflow uploads the model package and a validation report as the `experimental-carpet-reconstruction-onnx` artifact (90-day retention).

This is a real but **experimental self-supervised baseline**, not a production-quality general model. It does not use any RGB derivative as a label and does not infer a human pair decision. Validation covers synthetic downsampling of one held-out design only. A larger set of visually reviewed, aligned, lossless source/target pairs is still required before claiming reliable reconstruction on real carpet designs.


## Latest experimental-model result (2026-12-23)

The calibrated training run completed successfully:
- GitHub Actions run: [51329580027](https://github.com/saeedpaknia-droid/PersianCarpetStudio/actions/runs/51329580027).
- Artifact: `experimental-carpet-reconstruction-onnx`, containing ONNX weights, the checksum-bound manifest, and `training-report.json`.
- Training: 480 synthetic patches from five indexed original designs; one entire design held out.
- Held-out synthetic accuracy: 88.9151%; nearest-neighbor baseline: 88.9138% (about three more correctly predicted indices among 221,184 pixels).
- The nearest-neighbor prior strength was calibrated on that same validation set. This tiny difference is not an independent test and does not demonstrate a meaningful gain on real carpet maps.
- The model workflow also checks the ONNX graph, multiple dynamic source/target/palette sizes, PyTorch/ONNX numerical parity, and ONNX Runtime CPU inference.

This is an experimental engine wired into the WPF desktop UI, not a production-ready generative or semantic carpet model. It has not used human-approved pairs; no pair decision was inferred. The five user-excluded derivatives remain preserved but unused.
