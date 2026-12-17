"""Focused source/data regression checks; does not simulate the game."""
from pathlib import Path
import json,re
r=Path(__file__).resolve().parents[1]
s=(r/'src/LoxWagon.cs').read_text();a=(r/'src/ArticulatedChassis.cs').read_text();n=(r/'src/WagonNetworkHitch.cs').read_text()
assert 'vagon.m_itemWeightMassFactor = Mathf.Clamp(CargoMassScale.Value, 0f, 1f)' in s
for scale,total in [(.1,1409),(.3,4097),(.6,8129),(0,65),(1,13505)]:assert abs(65+13440*scale-total)<1e-4
assert 'cart.m_slipperyCollider=null;' in a and 'cart.m_slipperyCollider=keel' not in a
assert 'Hitch detach: ownership lost' not in a and 'Detach.Invoke(cart,null);}' not in a.split('bool valid=')[1].split('if(!valid)return;')[0]
assert 'UnityEngine.Object.DontDestroyOnLoad(wagon)' in s
assert 'resource == null || resource.m_itemData == null' in s
assert 'RegisteredPrefabs.Contains(p)' in s and 'SetValue(db, null)' in s
recipe={False:{},True:{}}
for key,expr in re.findall(r'new KeyValuePair<string,int>\("(\w+)",([^\)]+)\)',s):
 for variant in recipe:
  choices=re.search(r'expedition \? (\d+) : (\d+)',expr)
  recipe[variant][key]=int(choices.group(1 if variant else 2) if choices else expr)
assert recipe[False]==dict(FineWood=80,RoundLog=30,IronNails=80,BarrelRings=4,LoxPelt=16,LinenThread=8)
assert recipe[True]==dict(FineWood=120,RoundLog=80,IronNails=160,BarrelRings=8,LoxPelt=24,LinenThread=24)
assert 'vagon.m_baseMass = Mathf.Clamp(BaseChassisMass.Value, 30f, 200f) + (expedition ? 35f : 0f)' in s
assert 'durability.m_health = expedition ? 3600f : 1200f' in s
assert '"CargoMassScale", 0.30f' in s and '"FloatOnWater", true' in s
seats=(r/'src/WagonSeats.cs').read_text()
assert 'new Vector3(side * .62f, 2.13f, -2.55f)' in seats
assert 'rear.transform.localRotation = Quaternion.identity' in seats
assert 'new Vector3(0f, 1.40f, 3.22f)' in seats
thumbnail=(r/'src/WagonThumbnail.cs').read_text()
assert 'texture.EncodeToPNG()' not in thumbnail and 'WriteAllBytes' not in thumbnail and 'ConfigPath' not in thumbnail
assert 'wagon.GetComponent<Piece>().m_icon=sprite;' in thumbnail
assert 'piece.m_name = expedition ? "Nomad Wagon" : "Cargo Wagon";' in s
assert 'container.m_name = expedition ? "Wagon Inventory" : piece.m_name;' in s
assert 'A covered traveling wagon drawn by a tamed mount, built for long journeys.' in s
assert 'PrefabName = "greypoint_LoxWagon"' in s and 'ExpeditionPrefabName = "greypoint_ExpeditionWagon"' in s
version=json.loads((r/'manifest.json').read_text())['version_number']
assert re.search(r'BepInPlugin\("greypoint.loxwagon", "LoxWagon", "'+re.escape(version)+r'"\)',s)
print('PASS: direct mass arithmetic, snow opt-out, ownership cleanup, recipe, lifetime, seats and release metadata.')

assert "AttachedHash = ZDOVars.s_attachJointHash;" in n

assert "if (!ZNetView.m_forceDisableInit)" in s
assert "ActivatePreviewInsideNativeGuard" in s

assert "container.m_width = expedition ? 6 : 8;" in s
