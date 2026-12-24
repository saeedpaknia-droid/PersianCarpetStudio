#!/usr/bin/env python3
"""Verify and import the supplied Moris original/modified BMP pair.

Expected archive SHA-256:
4a197fcf45a343792af99d08561ba9fc1a90b0dc5ad54114a45cc1578288b34a

Run: python training/import_raw_moris_archive.py --archive Moris.zip --push
"""
from __future__ import annotations
# Import workflow also runs when this verifier changes.
import argparse, hashlib, io, json, subprocess, sys, zipfile
from pathlib import Path
from PIL import Image

BRANCH = "work/carpet-training-dataset-pipeline"
EXPECTED_ARCHIVE_SHA256 = "4a197fcf45a343792af99d08561ba9fc1a90b0dc5ad54114a45cc1578288b34a"
EXPECTED = {
    "Moris/9 moris orginal.bmp": {"role":"original","bytes":2865520,"mode":"P","width":1429,"height":2001},
    "Moris/6moris.bmp": {"role":"modified","bytes":5875646,"mode":"RGB","width":1142,"height":1714},
}
def sha(data: bytes) -> str: return hashlib.sha256(data).hexdigest()
def git(root: Path, *args: str, check=True):
    p=subprocess.run(["git",*args],cwd=root,stdout=subprocess.PIPE,stderr=subprocess.PIPE)
    if check and p.returncode: raise RuntimeError(p.stderr.decode(errors="replace"))
    return p
def run(root: Path, archive: Path, push: bool):
    if not archive.is_file(): raise RuntimeError(f"Archive missing: {archive}")
    raw=archive.read_bytes()
    if sha(raw)!=EXPECTED_ARCHIVE_SHA256: raise RuntimeError("Moris.zip SHA-256 mismatch; refusing import.")
    with zipfile.ZipFile(io.BytesIO(raw)) as z:
        bad=z.testzip()
        if bad: raise RuntimeError(f"ZIP CRC failure: {bad}")
        names={i.filename for i in z.infolist() if not i.is_dir() and i.filename.lower().endswith(".bmp")}
        if names!=set(EXPECTED): raise RuntimeError(f"Unexpected BMP inventory: {sorted(names)}")
        payload={}
        for name,meta in EXPECTED.items():
            data=z.read(name)
            if len(data)!=meta["bytes"]: raise RuntimeError(f"Byte count mismatch: {name}")
            with Image.open(io.BytesIO(data)) as im:
                im.load()
                got=(im.format,im.mode,im.width,im.height)
            want=("BMP",meta["mode"],meta["width"],meta["height"])
            if got!=want: raise RuntimeError(f"Image metadata mismatch {name}: {got} != {want}")
            payload[name]=data
    if not push:
        return {"status":"verified_only","archiveSha256":sha(raw),"images":len(payload),"next":"rerun with --push"}
    branch=git(root,"branch","--show-current").stdout.decode().strip()
    if branch!=BRANCH: raise RuntimeError(f"Wrong branch: {branch}")
    dirty=git(root,"status","--porcelain","--untracked-files=all").stdout.decode().splitlines()
    archive_rel=archive.resolve().relative_to(root.resolve()).as_posix()
    if any(line[3:].strip().strip('"')!=archive_rel for line in dirty):
        raise RuntimeError("Working tree contains unrelated changes; refusing to commit.")
    for name,data in payload.items():
        dest=root/"data/raw"/name
        dest.parent.mkdir(parents=True,exist_ok=True)
        if dest.exists() and dest.read_bytes()!=data: raise RuntimeError(f"Refusing to overwrite {dest}")
        dest.write_bytes(data)
    paths=[str(Path("data/raw/Moris")/Path(name).name) for name in payload]
    git(root,"add","--",*paths)
    if git(root,"diff","--cached","--quiet",check=False).returncode:
        git(root,"config","user.name","github-actions[bot]")
        git(root,"config","user.email","41898282+github-actions[bot]@users.noreply.github.com")
        git(root,"commit","-m","data(raw): add verified Moris original and modified BMP pair")
    git(root,"fetch","origin",BRANCH)
    remote=f"refs/remotes/origin/{BRANCH}"
    if git(root,"merge-base","--is-ancestor",remote,"HEAD",check=False).returncode:
        raise RuntimeError("Remote branch advanced/diverged; refusing non-fast-forward push.")
    head=git(root,"rev-parse","HEAD").stdout.decode().strip()
    remote_head=git(root,"rev-parse",remote).stdout.decode().strip()
    if head!=remote_head: git(root,"push","origin",f"HEAD:refs/heads/{BRANCH}")
    git(root,"fetch","origin",BRANCH)
    for name,meta in EXPECTED.items():
        path=f"data/raw/Moris/{Path(name).name}"
        got=git(root,"show",f"{remote}:{path}").stdout
        if len(got)!=meta["bytes"] or sha(got)!=sha(payload[name]):
            raise RuntimeError(f"Remote read-back SHA mismatch: {path}")
    return {"status":"raw_assets_ingested_verified","archiveSha256":sha(raw),"files":paths,"verifiedRemoteSha256":len(payload),"branchHead":git(root,"rev-parse",remote).stdout.decode().strip()}
def main():
    p=argparse.ArgumentParser()
    p.add_argument("--archive",type=Path,default=Path("Moris.zip"))
    p.add_argument("--push",action="store_true")
    a=p.parse_args()
    try: result=run(Path(__file__).resolve().parents[1],a.archive.resolve(),a.push)
    except Exception as e:
        print(f"IMPORT STOPPED: {e}",file=sys.stderr); return 2
    print(json.dumps(result,ensure_ascii=False,indent=2)); return 0
if __name__=="__main__": raise SystemExit(main())
