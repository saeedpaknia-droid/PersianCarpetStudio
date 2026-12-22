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

## Data requirements before training

Do not train from a handful of nearly identical crops. Collect varied,
correctly paired maps across different carpet styles, medallions, borders,
motifs, densities, palette sizes, and resize ratios. Keep every source and
target pair aligned in design intent and use an identical ordered palette.
Keep held-out carpet projects for validation and final evaluation.

No training run or trained ONNX weights are included yet. The dataset must be
collected and reviewed first; the preparation script intentionally does not
invent pairs, synthesize labels, or claim model quality.
