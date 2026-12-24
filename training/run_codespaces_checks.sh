#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

if ! command -v python3 >/dev/null 2>&1; then
  echo "ERROR: Python 3 is required in this Codespace." >&2
  exit 2
fi
if ! command -v dotnet >/dev/null 2>&1; then
  echo "ERROR: .NET SDK is required in this Codespace." >&2
  exit 2
fi

echo "== Python virtual environment and dependencies =="
if [ ! -x .venv/bin/python ]; then
  python3 -m venv .venv
fi
.venv/bin/python -m pip install --upgrade pip
.venv/bin/python -m pip install numpy pillow opencv-python-headless onnx onnxruntime
.venv/bin/python -m pip install torch --index-url https://download.pytorch.org/whl/cpu

echo "== Python syntax check =="
.venv/bin/python -m compileall -q training

echo "== Python unit tests =="
.venv/bin/python -m unittest discover -s training/tests -p "test_*.py" -v

echo "== .NET restore (Windows targeting from Linux) =="
dotnet restore PersianCarpetStudio.sln -p:EnableWindowsTargeting=true

echo "== .NET build (Windows targeting from Linux) =="
dotnet build PersianCarpetStudio.sln --configuration Release --no-restore -p:EnableWindowsTargeting=true

echo "== Core tests =="
dotnet test tests/PersianCarpetStudio.Core.Tests/PersianCarpetStudio.Core.Tests.csproj --configuration Release --no-build

echo "Checks completed. WPF runtime/UI tests still require Windows."
