"""Create a player install ZIP and a separate reproducible source archive."""
from pathlib import Path
import argparse
import json
import re
import struct
import zipfile


def archive(path, files, root):
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as bundle:
        for file in sorted(files):
            bundle.write(file, file.relative_to(root))
    print("Created", path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--icon", help="256×256 PNG exported by the thumbnail renderer")
    output = parser.add_mutually_exclusive_group()
    output.add_argument("--source-only", action="store_true", help="Save work in progress without creating an install ZIP")
    output.add_argument("--install-only", action="store_true", help="Create just the Thunderstore package")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    manifest = json.loads((root / "manifest.json").read_text())
    version = manifest["version_number"]
    source = (root / "src/LoxWagon.cs").read_text()
    assert re.search(r'BepInPlugin\("greypoint.loxwagon", "LoxWagon", "' + re.escape(version) + r'"\)', source), "Plugin/manifest version mismatch"
    assert manifest["name"] == "LoxWagon"
    if args.icon:
        data = Path(args.icon).read_bytes()
        assert data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", data[16:24]) == (256, 256), "Icon must be a 256×256 PNG"
        (root / "icon.png").write_bytes(data)
    out = root / "dist"
    out.mkdir(exist_ok=True)
    if not args.source_only:
        assert (root / "LoxWagon.dll").is_file(), "Compile the DLL first"
        changelog = (root / "CHANGELOG.md").read_text()
        assert re.search(r"^## " + re.escape(version) + r"\s*$", changelog, re.M), "Finalize the release changelog before packaging"
        icon = (root / "icon.png").read_bytes()
        assert icon[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", icon[16:24]) == (256, 256), "Icon must be a 256×256 PNG"
        names = ["LoxWagon.dll", "manifest.json", "README.md", "CHANGELOG.md", "icon.png"]
        archive(out / f"LoxWagon-{version}.zip", [root / name for name in names], root)
    if args.install_only:
        return
    files = [root / name for name in ["manifest.json", "README.md", "CHANGELOG.md", "TESTING.md", "DEVELOPMENT.md", "icon.png"]]
    for folder in ["src", "scripts", "validation", "authoring"]:
        files.extend(p for p in (root / folder).rglob("*") if p.is_file() and "__pycache__" not in p.parts)
    files.extend(root / name for name in ["assets/nomad-geometry.bin", "assets/runtime-layout.json", "assets/nomad-scene.json", "preview/dimensions.json"])
    files.extend(sorted((root / "preview").glob("review-rear-*.png")))
    files.extend(root / "preview" / name for name in ["review-roof-finish.png", "review-interior-finish.png"])
    files.extend(root / "preview" / name for name in ["review-starboard-fixtures.png", "review-port-table-space.png"])
    files.append(root / "preview/review-wheel-lashings.png")
    archive(out / f"LoxWagon-{version}-source.zip", files, root)


if __name__ == "__main__":
    main()
