#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

echo "== Python dependencies =="
python -m pip install --user numpy pillow opencv-python-headless

echo "== Python syntax check =="
python -m py_compile training/import_raw_gali_archive.py

echo "== Python unit tests =="
python -m unittest discover -s training/tests -p "test_*.py" -v

echo "== .NET restore (Windows targeting from Linux) =="
dotnet restore PersianCarpetStudio.sln -p:EnableWindowsTargeting=true

echo "== .NET build (Windows targeting from Linux) =="
dotnet build PersianCarpetStudio.sln --configuration Release --no-restore -p:EnableWindowsTargeting=true

echo "== Core tests =="
dotnet test tests/PersianCarpetStudio.Core.Tests/PersianCarpetStudio.Core.Tests.csproj --configuration Release --no-build

echo "Checks completed. WPF runtime/UI tests still require Windows."
