"""Verify exact recovered archives and import without executing mod code."""
import hashlib
import io
import re
import stat
import sys
import tempfile
from pathlib import Path, PurePosixPath
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
TARGET = Path(sys.argv[1]).resolve()
GROUPS = {
    "current": (4, 67142241, "43223cc2f9ece22f18936ed20194a316465be9925c8c64f8f23242532cad3f9b"),
    "history": (14, 292232130, "30cbad0c32b505b7d33e3bf50caf7413d79fb394d08821442986f0f611f8b7ae"),
}
EXPECTED = {}
for line in (ROOT / "SHA256SUMS.txt").read_text().splitlines():
    digest, path = line.split("  ", 1)
    assert re.fullmatch(r"[0-9a-f]{64}", digest)
    EXPECTED[path] = digest
assert len(EXPECTED) == 32
assert sum("/archive/" not in p for p in EXPECTED) == 6

def sha(data):
    return hashlib.sha256(data).hexdigest()

def put(path, data):
    rel = PurePosixPath(path)
    if rel.is_absolute() or ".." in rel.parts or "\\" in path:
        raise ValueError(f"Unsafe path: {path}")
    if rel.parts[0] not in {"BoneSpire", "DarkCellars", "LoxWagon"}:
        raise ValueError(f"Unexpected project: {path}")
    out = TARGET.joinpath(*rel.parts)
    if not out.resolve().is_relative_to(TARGET):
        raise ValueError(f"Escaped worktree: {path}")
    if out.exists():
        if not out.is_file() or out.read_bytes() != data:
            raise ValueError(f"Refusing to overwrite different file: {path}")
        return
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_bytes(data)

for group, (count, size, digest) in GROUPS.items():
    parts = [ROOT / "incoming" / f"valheim-{group}.part{i:02d}" for i in range(1, count + 1)]
    missing = [p.name for p in parts if not p.is_file()]
    if missing:
        print(f"{group}: waiting for {', '.join(missing)}")
        continue
    with tempfile.TemporaryDirectory() as tmp:
        combined = Path(tmp) / "payload.zip"
        h = hashlib.sha256()
        with combined.open("wb") as out:
            for i, p in enumerate(parts):
                b = p.read_bytes()
                expected_size = 20 * 1024 * 1024 if i < count - 1 else size - (count - 1) * 20 * 1024 * 1024
                if len(b) != expected_size:
                    raise ValueError(f"Unexpected part size: {p.name}")
                h.update(b)
                out.write(b)
        if combined.stat().st_size != size or h.hexdigest() != digest:
            raise ValueError(f"{group} payload hash mismatch")
        wanted = {p: d for p, d in EXPECTED.items() if ("/archive/" in p) == (group == "history")}
        with ZipFile(combined) as z:
            if len(z.namelist()) != len(wanted) or set(z.namelist()) != set(wanted):
                raise ValueError(f"Unexpected archive inventory: {group}")
            if z.testzip() is not None:
                raise ValueError(f"Outer ZIP CRC failure: {group}")
            for path, expected in wanted.items():
                b = z.read(path)
                if sha(b) != expected:
                    raise ValueError(f"Archive checksum mismatch: {path}")
                with ZipFile(io.BytesIO(b)) as original:
                    if original.testzip() is not None:
                        raise ValueError(f"Original ZIP CRC failure: {path}")
                put(path, b)
        print(f"{group}: verified {len(wanted)} original packages")

present = set()
for path, digest in EXPECTED.items():
    p = TARGET / path
    if p.exists():
        if sha(p.read_bytes()) != digest:
            raise ValueError(f"Existing archive checksum mismatch: {path}")
        present.add(path)

current = {p for p in EXPECTED if "/archive/" not in p}
source_count = 0
if current <= present:
    for path in sorted(p for p in current if "/source/" in p):
        with ZipFile(TARGET / path) as z:
            entries = [i for i in z.infolist() if not i.is_dir()]
            paths = [PurePosixPath(i.filename) for i in entries]
            if any(p.is_absolute() or ".." in p.parts or "\\" in i.filename or stat.S_ISLNK(i.external_attr >> 16)
                   for p, i in zip(paths, entries)):
                raise ValueError(f"Unsafe source ZIP: {path}")
            common_root = paths[0].parts[0] if all(len(p.parts) > 1 and p.parts[0] == paths[0].parts[0] for p in paths) else None
            seen = set()
            for p, i in zip(paths, entries):
                rel = PurePosixPath(*p.parts[1:]) if common_root else p
                dest = str(PurePosixPath(path).parent / "current" / rel)
                if dest in seen:
                    raise ValueError(f"Duplicate source path: {dest}")
                seen.add(dest)
                put(dest, z.read(i))
                source_count += 1
    if source_count != 226:
        raise ValueError(f"Unexpected extracted source count: {source_count}")

print(f"Verified {len(present)}/32 original archives and {source_count} current source files")
if present:
    # Reconcile only the known recovery wording, leaving unrelated edits intact.
    status = f"Verified {len(present)} of 32 recovered original ZIPs in GitHub."
    if source_count:
        status += " All six current packages and 226 extracted source files are present under each mod's source/ and releases/ folders."
    if len(present) < 32:
        status += " Remaining historical packages are pending import."
    marker = "<!-- recovery-import-status -->"
    block = f"{marker}\n{status}\n{marker}"
    for name in ["README.md", "RECOVERED-PACKAGES.md"]:
        p = TARGET / name
        s = p.read_text()
        if marker in s:
            s = re.sub(re.escape(marker) + r".*?" + re.escape(marker), lambda m: block, s, flags=re.S)
        else:
            s = s.replace("The ZIP payloads have not yet been transferred into this GitHub repository. The checksum paths describe the intended import layout, not present repository files.", "")
            s = s.replace("**Binary import remains pending.** This inventory does not represent committed ZIPs.", "")
            s = s.rstrip() + "\n\n" + block + "\n"
        p.write_text(s)
    if source_count:
        for name in ["LoxWagon/README.md", "BoneSpire/README.md", "DarkCellars/README.md"]:
            p = TARGET / name
            s = p.read_text()
            s = s.replace("ZIP import pending", "Current source and release ZIP import verified")
            s = s.replace("Source and installer Current source and release ZIP import verified", "Source and installer ZIP import verified")
            if "[Current source](source/current/)" not in s:
                s = s.rstrip() + "\n\n[Current source](source/current/) | [Releases](releases/)\n"
            p.write_text(s)
