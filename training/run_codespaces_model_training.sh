#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

PYTHON=".venv/bin/python"
if [ ! -x "$PYTHON" ]; then
  python -m venv .venv
fi

"$PYTHON" -m pip install --upgrade pip
"$PYTHON" -m pip install numpy pillow onnx onnxruntime
"$PYTHON" -m pip install torch --index-url https://download.pytorch.org/whl/cpu

EPOCHS="${EPOCHS:-1000}"
STEPS_PER_EPOCH="${STEPS_PER_EPOCH:-200}"
CALIBRATION_STEPS="${CALIBRATION_STEPS:-64}"
FINAL_TEST_STEPS="${FINAL_TEST_STEPS:-128}"
PATCH_SIZE="${PATCH_SIZE:-32}"
CHANNELS="${CHANNELS:-16}"
CPU_THREADS="${CPU_THREADS:-2}"

echo "Training configuration:"
echo "  synthetic training examples: $((EPOCHS * STEPS_PER_EPOCH))"
echo "  epochs: $EPOCHS; steps/epoch: $STEPS_PER_EPOCH"
echo "  patch size: $PATCH_SIZE; channels: $CHANNELS; CPU threads: $CPU_THREADS"
echo "Output: codespaces-trained-model/"

"$PYTHON" -m unittest training.tests.model_engine_tests -v

"$PYTHON" -m training.train_palette_index_model \
  --manifest data/raw/manifest.json \
  --repository-root . \
  --output-dir codespaces-trained-model \
  --epochs "$EPOCHS" \
  --steps-per-epoch "$STEPS_PER_EPOCH" \
  --calibration-steps "$CALIBRATION_STEPS" \
  --final-test-steps "$FINAL_TEST_STEPS" \
  --patch-size "$PATCH_SIZE" \
  --channels "$CHANNELS" \
  --learning-rate 0.001 \
  --minimum-learning-rate 0.00005 \
  --seed 20261226 \
  --cpu-threads "$CPU_THREADS"

echo "Training and ONNX validation completed."
echo "Review the report and checksums in codespaces-trained-model/ before committing model artifacts."
