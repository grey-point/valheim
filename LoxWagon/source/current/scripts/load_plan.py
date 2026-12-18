"""Sync the reviewed placements to the game with the fitted canopy."""
import json,subprocess,sys
from pathlib import Path
root=Path(__file__).resolve().parents[1]
from drape import surface
from carving import TIED_ROWS
data=json.loads((root/'validation/data/layout.json').read_text())
items=data['items']
assert all(q['kind'][0] in 'CB' for q in items)
def vec(v):return 'new Vector3('+','.join(f'{x:.7f}f' for x in v)+')'
p=root/'src/CargoLayout.cs'
s=p.read_text()
rows=''.join('new Item("%s",%d,%s,%s),\n'%(i['kind'],i['stage'],vec(i['position']),vec(i['angles'])) for i in items)
start=s.index('new Item("')
s=s[:start]+rows+s[s.index('};',start):]
cases=''.join('case "'+k+'":return '+vec(v)+';\n' for k,v in data['sizes'].items())
s=s[:s.index('case "C0"')]+cases+s[s.index('default:throw'):]
s=s.split('internal static readonly int[] TieRows=')[0].split('internal static readonly float[] CoverHeights=')[0]
s+='internal static readonly int[] TieRows={'+','.join(map(str,TIED_ROWS))+'};\n'
s+='internal static readonly float[] CoverHeights={\n'
s+=''.join(','.join(f'{v:.7f}f' for v in row)+',\n' for row in surface(data))
p.write_text(s+'};\n} }\n')
subprocess.run([sys.executable,str(root/'scripts/generate_collision.py')],check=True)
