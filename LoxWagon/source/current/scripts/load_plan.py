"""Sync the reviewed placements to the game without altering the locked canopy."""
import json,subprocess,sys
from pathlib import Path
root=Path(__file__).resolve().parents[1]
items=json.loads((root/'validation/data/layout.json').read_text())['items']
assert all(q['kind'][0] in 'CB' for q in items)
def vec(v):return 'new Vector3('+','.join(f'{x:.7f}f' for x in v)+')'
p=root/'src/CargoLayout.cs'
s=p.read_text()
rows=''.join('new Item("%s",%d,%s,%s),\n'%(i['kind'],i['stage'],vec(i['position']),vec(i['angles'])) for i in items)
start=s.index('new Item("')
p.write_text(s[:start]+rows+s[s.index('};',start):])
subprocess.run([sys.executable,str(root/'scripts/generate_collision.py')],check=True)
