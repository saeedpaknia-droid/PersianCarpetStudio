#!/usr/bin/env python3
"""Verify and import the original Gali BMP files into the raw-assets folder.

Run from any directory inside the checked-out repository:
    python training/import_raw_gali_archive.py --archive Gali.zip --push

Requires Pillow. The companion palette-audit utility also uses NumPy.
The script preserves original BMP bytes, palette indices, file names and dimensions.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import subprocess
import sys
import zipfile
from pathlib import Path
from typing import Any

from PIL import Image

REPOSITORY = "saeedpaknia-droid/PersianCarpetStudio"
BRANCH = "work/carpet-training-dataset-pipeline"
MANIFEST_PATH = Path("data/raw/manifest.json")


class ImportErrorSafe(RuntimeError):
    pass


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def git(root: Path, *args: str, check: bool = True) -> subprocess.CompletedProcess[bytes]:
    result = subprocess.run(
        ["git", *args],
        cwd=root,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
    )
    if check and result.returncode:
        message = result.stderr.decode("utf-8", errors="replace").strip()
        raise ImportErrorSafe(f"git {' '.join(args)} failed: {message}")
    return result


def safe_relative_path(value: str) -> Path:
    path = Path(value)
    if path.is_absolute() or not path.parts or any(part in ("..", "") for part in path.parts):
        raise ImportErrorSafe(f"Unsafe destination path in manifest: {value!r}")
    return path


def load_and_validate(root: Path, archive: Path) -> tuple[dict[str, Any], list[tuple[dict[str, Any], bytes]]]:
    manifest_file = root / MANIFEST_PATH
    if not manifest_file.is_file():
        raise ImportErrorSafe(f"Manifest not found: {manifest_file}")
    try:
        manifest = json.loads(manifest_file.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise ImportErrorSafe(f"Cannot read manifest: {exc}") from exc

    source = manifest.get("sourceArchive", {})
    expected_archive_hash = source.get("sha256")
    if not archive.is_file():
        raise ImportErrorSafe(f"Archive not found: {archive}")
    actual_archive_hash = sha256_file(archive)
    if actual_archive_hash != expected_archive_hash:
        raise ImportErrorSafe(
            f"Gali.zip SHA-256 mismatch: expected {expected_archive_hash}, got {actual_archive_hash}"
        )
    expected_archive_bytes = source.get("compressedBytes")
    if expected_archive_bytes and archive.stat().st_size != expected_archive_bytes:
        raise ImportErrorSafe(
            f"Archive size mismatch: expected {expected_archive_bytes}, got {archive.stat().st_size}"
        )

    all_records = manifest.get("files")
    if not isinstance(all_records, list):
        raise ImportErrorSafe("Manifest file inventory is missing or invalid.")
    # The shared raw manifest may also contain assets from later archives.
    # Validate only records owned by Gali.zip.
    records = [
        item for item in all_records
        if isinstance(item, dict)
        and isinstance(item.get("sourceArchivePath"), str)
        and item["sourceArchivePath"].startswith("Gali/")
    ]
    if len(records) != source.get("expectedBmpCount"):
        raise ImportErrorSafe(
            "Gali manifest inventory has an unexpected length: "
            f"expected {source.get('expectedBmpCount')}, found {len(records)}."
        )

    try:
        with zipfile.ZipFile(archive, "r") as zipped:
            bad_member = zipped.testzip()
            if bad_member:
                raise ImportErrorSafe(f"ZIP CRC check failed for {bad_member}")
            actual_members = {
                item.filename for item in zipped.infolist()
                if not item.is_dir() and item.filename.lower().endswith(".bmp")
            }
            expected_members = {item["sourceArchivePath"] for item in records}
            if actual_members != expected_members:
                missing = sorted(expected_members - actual_members)
                extra = sorted(actual_members - expected_members)
                raise ImportErrorSafe(f"ZIP/manifest member mismatch. Missing={missing}; extra={extra}")

            verified: list[tuple[dict[str, Any], bytes]] = []
            for item in records:
                data = zipped.read(item["sourceArchivePath"])
                digest = sha256_bytes(data)
                if len(data) != item["bytes"] or digest != item["sha256"]:
                    raise ImportErrorSafe(
                        f"File integrity mismatch for {item['sourceArchivePath']}: "
                        f"bytes={len(data)}, sha256={digest}"
                    )
                try:
                    with Image.open(io.BytesIO(data)) as image:
                        image.load()
                        actual = (image.format, image.mode, image.width, image.height)
                except Exception as exc:
                    raise ImportErrorSafe(f"Cannot decode {item['sourceArchivePath']}: {exc}") from exc
                expected = (
                    "BMP",
                    item["expectedMode"],
                    item["width"],
                    item["height"],
                )
                if actual != expected:
                    raise ImportErrorSafe(
                        f"Image metadata mismatch for {item['sourceArchivePath']}: "
                        f"expected {expected}, got {actual}"
                    )
                safe_relative_path(item["relativePath"])
                verified.append((item, data))
    except zipfile.BadZipFile as exc:
        raise ImportErrorSafe(f"Invalid ZIP archive: {exc}") from exc

    return manifest, verified


def verify_remote_assets(root: Path, records: list[dict[str, Any]], ref: str) -> None:
    for item in records:
        relative = item["relativePath"]
        result = git(root, "show", f"{ref}:{relative}")
        actual_hash = sha256_bytes(result.stdout)
        if len(result.stdout) != item["bytes"] or actual_hash != item["sha256"]:
            raise ImportErrorSafe(
                f"Remote read-back mismatch for {relative}: "
                f"bytes={len(result.stdout)}, sha256={actual_hash}"
            )



def push_if_ahead(root: Path, remote_ref: str) -> bool:
    """Push only when this checkout contains a commit absent from the fetched remote."""
    git(root, "fetch", "origin", BRANCH)
    local_head = git(root, "rev-parse", "HEAD").stdout.decode().strip()
    remote_head = git(root, "rev-parse", remote_ref).stdout.decode().strip()
    if local_head == remote_head:
        return False
    ancestor = git(root, "merge-base", "--is-ancestor", remote_ref, "HEAD", check=False)
    if ancestor.returncode != 0:
        raise ImportErrorSafe(
            "Remote branch advanced during import; refusing a non-fast-forward push. "
            "Re-run the workflow against the latest branch."
        )
    git(root, "push", "origin", f"HEAD:refs/heads/{BRANCH}")
    return True

def run_import(root: Path, archive: Path, push: bool) -> dict[str, Any]:
    manifest, verified = load_and_validate(root, archive)
    records = manifest["files"]
    summary = {
        "archiveSha256": manifest["sourceArchive"]["sha256"],
        "archiveBytes": archive.stat().st_size,
        "imageCount": len(verified),
        "imageBytes": sum(item["bytes"] for item in records),
        "originals": sum(item["role"] == "original" for item in records),
        "derivatives": sum(item["role"] == "derivative" for item in records),
    }
    if not push:
        return {
            **summary,
            "status": "verified_only",
            "nextCommand": "python training/import_raw_gali_archive.py --archive Gali.zip --push",
        }

    branch_name = git(root, "branch", "--show-current").stdout.decode().strip()
    if branch_name != BRANCH:
        raise ImportErrorSafe(f"Checkout branch {BRANCH!r} first; current branch is {branch_name!r}.")

    origin_url = git(root, "remote", "get-url", "origin").stdout.decode().strip()
    normalized_remote = origin_url.replace("\\", "/").rstrip("/").lower()
    if normalized_remote.endswith(".git"):
        normalized_remote = normalized_remote[:-4]
    expected_suffix = REPOSITORY.lower()
    if not normalized_remote.endswith(expected_suffix):
        raise ImportErrorSafe(
            f"origin does not point to {REPOSITORY}. Current origin: {origin_url}"
        )

    archive_relative = None
    try:
        archive_relative = archive.resolve().relative_to(root.resolve()).as_posix()
    except ValueError:
        pass
    dirty = git(root, "status", "--porcelain", "--untracked-files=all").stdout.decode().splitlines()
    unexpected = []
    for line in dirty:
        changed_path = line[3:].strip().strip('"')
        if archive_relative and changed_path == archive_relative:
            continue
        unexpected.append(line)
    if unexpected:
        raise ImportErrorSafe(
            "Working tree is not clean. Commit or stash other changes first:\n" + "\n".join(unexpected)
        )

    git(root, "fetch", "origin", BRANCH)
    remote_ref = f"refs/remotes/origin/{BRANCH}"
    git(root, "rev-parse", "--verify", remote_ref)
    ancestor = git(root, "merge-base", "--is-ancestor", remote_ref, "HEAD", check=False)
    if ancestor.returncode != 0:
        raise ImportErrorSafe("Local branch is behind or diverged from origin. Run git pull --ff-only first.")

    written = 0
    for item, data in verified:
        destination = root / safe_relative_path(item["relativePath"])
        destination.parent.mkdir(parents=True, exist_ok=True)
        if destination.exists():
            if sha256_file(destination) != item["sha256"]:
                raise ImportErrorSafe(
                    f"Refusing to overwrite an existing file with different bytes: {destination}"
                )
            continue
        destination.write_bytes(data)
        written += 1

    git(root, "add", "--", *[item["relativePath"] for item in records])
    staged = git(root, "diff", "--cached", "--quiet", check=False)
    if staged.returncode != 0:
        git(root, "commit", "-m", "data(raw): add verified original Gali BMP assets")

    push_if_ahead(root, remote_ref)
    git(root, "fetch", "origin", BRANCH)
    local_head = git(root, "rev-parse", "HEAD").stdout.decode().strip()
    remote_head = git(root, "rev-parse", remote_ref).stdout.decode().strip()
    if local_head != remote_head:
        raise ImportErrorSafe("Push completed but origin branch head does not match local HEAD.")
    verify_remote_assets(root, records, remote_ref)

    already_verified = (
        manifest.get("datasetStatus") == "raw_assets_ingested_verified"
        and manifest.get("sourceArchive", {}).get("imagePayloadStoredInRepository") is True
        and all(item.get("payloadStoredInRepository") is True for item in records)
    )
    manifest["datasetStatus"] = "raw_assets_ingested_verified"
    manifest["sourceArchive"]["imagePayloadStoredInRepository"] = True
    manifest["sourceArchive"]["storedInRepository"] = False
    if not already_verified:
        manifest["sourceArchive"]["ingestedCommit"] = remote_head
    for item in manifest["files"]:
        item["payloadStoredInRepository"] = True

    manifest_file = root / MANIFEST_PATH
    manifest_file.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    git(root, "add", "--", MANIFEST_PATH.as_posix())
    staged_manifest = git(root, "diff", "--cached", "--quiet", check=False)
    if staged_manifest.returncode != 0:
        git(root, "commit", "-m", "docs(data): mark raw Gali assets verified in repository")
    push_if_ahead(root, remote_ref)

    final_ref = f"refs/remotes/origin/{BRANCH}"
    final_head = git(root, "rev-parse", final_ref).stdout.decode().strip()
    verify_remote_assets(root, records, final_ref)
    remote_manifest_bytes = git(root, "show", f"{final_ref}:{MANIFEST_PATH.as_posix()}").stdout
    remote_manifest = json.loads(remote_manifest_bytes.decode("utf-8"))
    if remote_manifest.get("datasetStatus") != "raw_assets_ingested_verified":
        raise ImportErrorSafe("Remote manifest did not retain the verified ingestion status.")
    remote_gali_records = [
        item for item in remote_manifest["files"]
        if isinstance(item, dict)
        and isinstance(item.get("sourceArchivePath"), str)
        and item["sourceArchivePath"].startswith("Gali/")
    ]
    if len(remote_gali_records) != manifest["sourceArchive"]["expectedBmpCount"] or not all(
        item.get("payloadStoredInRepository") is True for item in remote_gali_records
    ):
        raise ImportErrorSafe("Remote manifest does not confirm every Gali archive file.")

    return {
        **summary,
        "status": "raw_assets_ingested_verified",
        "filesWrittenLocally": written,
        "uploadedCommit": remote_head,
        "verifiedBranchHead": final_head,
        "remoteSha256Checks": len(records),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archive", type=Path, default=Path("Gali.zip"))
    parser.add_argument(
        "--push",
        action="store_true",
        help="extract, commit, push, read all Gali archive files back from origin, and verify SHA-256",
    )
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    archive = args.archive.resolve()

    try:
        result = run_import(root, archive, args.push)
    except ImportErrorSafe as exc:
        print(f"IMPORT STOPPED: {exc}", file=sys.stderr)
        return 2

    print(json.dumps(result, ensure_ascii=False, indent=2))
    if result["status"] == "verified_only":
        print("\nArchive checks passed. No files were written or committed.")
    else:
        print(f"\nAll {result['imageCount']} Gali BMP files were read back from origin and their SHA-256 hashes matched.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
