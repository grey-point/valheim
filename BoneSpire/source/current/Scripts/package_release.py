"""Package a Release build and its matching source. Run from any directory."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import struct
from tempfile import NamedTemporaryFile
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]
MENU_ICONS = ("greater-icon.png", "lesser-icon.png")
ASSETS = [f"{model}{detail}.bsm" for model in ("greater", "lesser", "lesser_v1", "lesser_v2")
          for detail in ("", "_lod1", "_lod2")] + list(MENU_ICONS) + ["hanger.bsm"]
PUBLIC_FILES = ("manifest.json", "README.md", "CHANGELOG.md", "icon.png")


def archive(path, entries):
    with NamedTemporaryFile(dir=path.parent, suffix=".tmp", delete=False) as temp:
        pending = Path(temp.name)
    try:
        with ZipFile(pending, "w", ZIP_DEFLATED, compresslevel=6) as output:
            for name, src in sorted(entries.items()):
                output.write(src, name)
        with pending.open("rb") as raw, ZipFile(raw) as completed:
            if set(completed.namelist()) != set(entries) or len(completed.infolist()) != len(entries):
                raise ValueError("Unexpected archive layout")
            for name, src in entries.items():
                if completed.read(name) != src.read_bytes():
                    raise ValueError("Archive verification failed for " + name)
            os.fsync(raw.fileno())
        pending.replace(path)
    finally:
        if pending.exists():
            pending.unlink()
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    print(f"{path.name}  {path.stat().st_size} bytes  SHA256 {digest}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ROOT / "dist")
    out = parser.parse_args().output.resolve()
    out.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
    version = manifest["version_number"]
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        raise ValueError("Invalid manifest version")
    if f'const string Version = "{version}"' not in (ROOT / "Source/BoneSpirePlugin.cs").read_text(encoding="utf-8"):
        raise ValueError("Manifest and plugin version differ")
    if struct.unpack(">II", (ROOT / "icon.png").read_bytes()[16:24]) != (256, 256):
        raise ValueError("Thunderstore icon must be 256 by 256 pixels")
    dll = ROOT / "bin/Release/net48/BoneSpire.dll"
    base = "BepInEx/plugins/BoneSpire/"
    public = {n: ROOT / n for n in PUBLIC_FILES}
    assets = {"Assets/" + n: ROOT / "Assets" / n for n in ASSETS}
    release = dict(public)
    release[base + "BoneSpire.dll"] = dll
    release.update({base + n: path for n, path in assets.items()})
    source = {**public, **assets}
    for name in ("BoneSpire.csproj", "packages.lock.json", "build.ps1", "BUILDING.md",
                 "Scripts/package_release.py", "Scripts/carve.py", "Scripts/common.py", "Scripts/crown.py","Scripts/model.py","Scripts/bake_release.py", "Artwork/thunderstore-icon.png"):
        source[name] = ROOT / name
    for folder, pattern in (("Source", "*.cs"), ("Tests", "*.cs"), ("Tests", "*.csproj"), ("Tests/Diagnostics", "*.py"), ("Tests/Diagnostics", "*.md")):
        for path in (ROOT / folder).glob(pattern):
            if not path.name.startswith("."):
                source[path.relative_to(ROOT).as_posix()] = path
    project = f"BoneSpire_{version}"
    archive(out / (project + ".zip"), release)
    archive(out / (project + "_Source.zip"), {project + "/" + n: path for n, path in source.items()})


if __name__ == "__main__":
    main()
