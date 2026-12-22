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

## Audit dataset quality before training

Run the audit against the prepared index:

```bash
python training/audit_dataset.py --input-dir training/samples --index-path training/prepared/dataset-index.json --output training/prepared/dataset-audit.json
```

The report includes sample and project counts, split sizes, source/target
dimension distributions, palette-size and palette-index usage, unchanged
source/target pairs, exact duplicate pairs, and warnings for small or
unvalidated datasets. Review duplicate and unchanged-pair warnings before
training; they can distort evaluation or teach the model an identity mapping.
The audit does not modify or remove source samples.

Run its tests from the repository root:

```bash
python -m unittest discover -s training/tests -v
```

## Data requirements before training

Do not train from a handful of nearly identical crops. Collect varied,
correctly paired maps across different carpet styles, medallions, borders,
motifs, densities, palette sizes, and resize ratios. Keep every source and
target pair aligned in design intent and use an identical ordered palette.
Keep held-out carpet projects for validation and final evaluation.

No training run or trained ONNX weights are included yet. The dataset must be
collected and reviewed first; the preparation script intentionally does not
invent pairs, synthesize labels, or claim model quality.

## Train and export a compatible ONNX model

The repository includes a palette-aware residual CNN and a supervised training
entry point. Training is intentionally separate from the Windows application:
the application runs ONNX inference, while Python is used to train and package
the model.

Install the optional training dependencies:

```bash
python -m pip install -r training/requirements.txt
```

Prepare and audit the exported pairs as described above, then train:

```bash
python training/train_model.py --input-dir training/samples --index-path training/prepared/dataset-index.json --epochs 30 --device cpu
```

Use `--device auto` to select CUDA when a compatible PyTorch/CUDA installation
is available. CPU mode is the default and is the safest starting point on older
workstation GPUs. Training processes one carpet pair at a time; large,
high-resolution maps can require substantial memory and time. Start with a
small, representative dataset and inspect the held-out project accuracy before
trusting the output.

The command writes a PyTorch checkpoint and two ONNX package files under
`training/output/` by default. Before writing the manifest, it runs ONNX graph
checking and CPU inference tests at two different source sizes, target sizes,
and palette sizes to verify the desktop tensor contract:
- `carpet-reconstruction.onnx`
- `carpet-reconstruction.manifest.json`

Select the generated manifest in the Windows AI Resize panel. The manifest
contains the SHA-256 checksum and the exact tensor contract expected by the
desktop ONNX runtime. The ONNX model scores only the source palette entries;
the application converts scores to discrete palette indices, never blended
RGB colors.

The model is an initial trainable baseline, not a pre-trained production model.
Its quality depends on the size, correctness, diversity, and human review of
the paired carpet maps. A successful training run or export is not itself
proof of acceptable carpet-design quality. Keep held-out carpet projects for
validation and review reconstructed maps before using them for production.

## Evaluate model quality

After training, measure the held-out validation projects and compare the
network with a deterministic nearest-neighbor resize baseline:

```bash
python training/evaluate_model.py --checkpoint training/output/carpet-model.pt --input-dir training/samples --index-path training/prepared/dataset-index.json --split validation --output training/output/evaluation-report.json
```

The JSON report contains overall exact-knot accuracy, exact-map matches,
per-project scores, per-palette-index recall, and the nearest-neighbor
baseline. Review the report and the reconstructed maps together; a higher
pixel score alone does not establish that motifs, borders, or medallions are
visually and structurally acceptable. Keep validation projects separate from
training data. The evaluator requires the optional PyTorch training
dependencies and a checkpoint produced by `train_model.py`.
