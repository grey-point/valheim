"""Check direct bed and cargo contacts in the exposed stacks at first appearance."""
from pathlib import Path
import json
import sys
import numpy as np

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / 'scripts'))
from cargo_contact import shape, bed_height, gap

data = json.loads((root / 'validation/data/layout.json').read_text())
items = data['items']
assert set(q['kind'] for q in items) == {'C0', 'C1', 'C2', 'C3', 'B0', 'B1', 'B2', 'B3', 'B4', 'C4'}
bodies = [shape(q, data['sizes']) for q in items]

# A single low corner can satisfy a vertical gap test while leaving a visible
# wedge of air. Both bottom edges should sit on the curved bed in these rows.
on_curve = [5, 6, 9, 10, 16, 20, 23, 24, 27, 37, 41, 87, 88, 90, 91, 92,
            96, 97, 98, 99, 103, 104, 111, 129]
for i in on_curve:
    v = bodies[i]
    assert items[i]['support'] == -1 and len(v) == 8
    clearances = v[:, 1] - bed_height(v[:, 0])
    assert np.count_nonzero(abs(clearances) < .0002) == 4, (i, clearances)

# check_geometry already tests each primary contact. Check the other side
# of each bridge or leaning piece as well, including later rows of this file
# that appear in the same load stage or earlier.
second_contact = {21: 96, 25: 7, 30: 12, 42: 30, 45: 36, 52: 35, 55: 45,
                  63: 142, 86: 52, 89: 102, 106: 130, 113: 26, 114: 32,
                  116: 132, 120: 38}
for i, j in second_contact.items():
    assert items[i]['support'] != j and items[j]['stage'] <= items[i]['stage']
    clearance = gap(bodies[i], bodies[j])
    assert 0 <= clearance <= .0002, (i, j, clearance)

# The end of a horizontal barrel narrows. Keep the top rear crate centered
# on the crown, within the span of the hoops instead of on the barrel head.
crate, cask = items[77], items[62]
assert crate['support'] == 62 and cask['angles'] == [90, 90, 0]
dx, dy, dz = np.subtract(crate['position'], cask['position'])
assert abs(dx) < .05 and abs(dz) < .001
assert np.ptp(bodies[77][:, 1]) <= data['sizes'][crate['kind']][1] + .001

# The crate that used to balance on the tapered head now sits on a flat box.
assert items[121]['support'] == 89 and items[89]['kind'][0] == 'C'
assert np.max(abs(bodies[121][:,[0,2]].mean(0) - bodies[89][:,[0,2]].mean(0))) < .04

print('PASS:', len(on_curve), 'crates seated along both bed edges;',
      len(second_contact), 'double contacts; rear top crate centered over cask.')
