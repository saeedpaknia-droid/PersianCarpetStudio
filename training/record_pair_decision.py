#!/usr/bin/env python3
"""Record an explicit human decision for one raw original/derivative pair.

The command never infers approval from metrics. It binds the decision to the
exact manifest SHA-256 values so later file changes invalidate the decision.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from datetime import datetime, timezone
from pathlib import Path
from typing import Any


class DecisionError(ValueError):
    pass


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def record_decision(
    manifest_path: Path,
    repository_root: Path,
    decisions_path: Path,
    design: str,
    derivative_name: str,
    decision: str,
    reviewer: str,
    rationale: str,
    replace: bool = False,
) -> dict[str, Any]:
    if decision not in {"approved", "rejected", "needs-review"}:
        raise DecisionError("decision must be approved, rejected, or needs-review")
    if not reviewer.strip():
        raise DecisionError("reviewer is required")
    if not rationale.strip():
        raise DecisionError("rationale is required")

    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise DecisionError(f"cannot read manifest: {exc}") from exc
    files = manifest.get("files") if isinstance(manifest, dict) else None
    if not isinstance(files, list):
        raise DecisionError("manifest.files must be an array")

    originals = [item for item in files
                 if item.get("design") == design and item.get("role") == "original"]
    derivatives = [item for item in files
                   if item.get("design") == design and item.get("role") == "derivative"
                   and item.get("fileName") == derivative_name]
    if len(originals) != 1 or len(derivatives) != 1:
        raise DecisionError("design must resolve to exactly one original and the named derivative")
    original, derivative = originals[0], derivatives[0]

    original_path = repository_root / original["relativePath"]
    derivative_path = repository_root / derivative["relativePath"]
    if not original_path.is_file() or not derivative_path.is_file():
        raise DecisionError("both raw image files must exist in the repository checkout")
    original_hash, derivative_hash = sha256(original_path), sha256(derivative_path)
    if original_hash != original.get("sha256") or derivative_hash != derivative.get("sha256"):
        raise DecisionError("raw image SHA-256 does not match the manifest")

    if decisions_path.exists():
        try:
            document = json.loads(decisions_path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            raise DecisionError(f"cannot read existing decisions: {exc}") from exc
    else:
        document = {"schemaVersion": 1, "decisions": []}
    if not isinstance(document, dict) or document.get("schemaVersion") != 1:
        raise DecisionError("unsupported decisions document schema")
    records = document.get("decisions")
    if not isinstance(records, list):
        raise DecisionError("decisions must be an array")

    key = (design, derivative_name)
    existing = [entry for entry in records
                if (entry.get("design"), entry.get("derivativeFileName")) == key]
    if existing and not replace:
        raise DecisionError("a decision already exists for this pair; use --replace to revise it")
    if existing:
        records[:] = [entry for entry in records
                      if (entry.get("design"), entry.get("derivativeFileName")) != key]

    record = {
        "design": design,
        "originalFileName": original["fileName"],
        "derivativeFileName": derivative_name,
        "originalSha256": original_hash,
        "derivativeSha256": derivative_hash,
        "decision": decision,
        "reviewer": reviewer.strip(),
        "rationale": rationale.strip(),
        "reviewedAtUtc": datetime.now(timezone.utc).isoformat(),
    }
    records.append(record)
    records.sort(key=lambda item: (item["design"], item["derivativeFileName"]))
    decisions_path.parent.mkdir(parents=True, exist_ok=True)
    decisions_path.write_text(json.dumps(document, ensure_ascii=False, indent=2) + "\n",
                              encoding="utf-8")
    return record


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, default=Path("data/raw/manifest.json"))
    parser.add_argument("--repository-root", type=Path, default=Path("."))
    parser.add_argument("--decisions", type=Path, default=Path("data/curation/pair-decisions.json"))
    parser.add_argument("--design", required=True)
    parser.add_argument("--derivative", required=True, help="Exact derivative filename from manifest")
    parser.add_argument("--decision", required=True, choices=("approved", "rejected", "needs-review"))
    parser.add_argument("--reviewer", required=True)
    parser.add_argument("--rationale", required=True)
    parser.add_argument("--replace", action="store_true")
    args = parser.parse_args()
    try:
        record = record_decision(
            args.manifest, args.repository_root, args.decisions, args.design,
            args.derivative, args.decision, args.reviewer, args.rationale, args.replace)
    except DecisionError as exc:
        parser.error(str(exc))
    print(json.dumps(record, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
