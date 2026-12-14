"""Create local mod-manager/manual-install and source archives. Does not publish."""
from pathlib import Path
import json, zipfile, argparse
p=argparse.ArgumentParser();p.add_argument('--output',default='dist');a=p.parse_args()
root=Path(__file__).resolve().parents[1]
out=Path(a.output).resolve();out.mkdir(parents=True,exist_ok=True)
version=json.loads((root/'manifest.json').read_text())['version_number']
if not (root/'DarkCellars.dll').is_file():raise SystemExit('Build DarkCellars.dll first.')
common=['manifest.json','README.md','CHANGELOG.md','TESTING.md','icon.png','BUILD-INFO.json']
release=out/f'DarkCellars-{version}-alpha.zip'
with zipfile.ZipFile(release,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for name in common:z.write(root/name,name)
 z.write(root/'DarkCellars.dll','BepInEx/plugins/DarkCellars/DarkCellars.dll')
source=out/f'DarkCellars-{version}-alpha-source.zip'
with zipfile.ZipFile(source,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for file in sorted(root.rglob('*')):
  if not file.is_file():continue
  rel=file.relative_to(root)
  if any(x in rel.parts for x in ('bin','dist','__pycache__')) or file.suffix=='.dll':continue
  z.write(file,str(Path(f'DarkCellars-{version}-source')/rel))
for file in (release,source):print(str(file))
