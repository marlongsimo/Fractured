"""Portable archive, import inventory and instance consistency checks. Run at project root."""
from pathlib import Path
import collections,json,ast,wave,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
a=json.loads((root/'Tools/Tide.json').read_text())['items']
models={p.stem for p in (root/'SourceArt/Models').glob('*.fbx')}
assert len(models)==33
for f in (root/'SourceArt/Models').glob('*.fbx'):assert f.read_bytes().startswith(b'Kaydara FBX Binary')
for f in (root/'SourceArt').glob('*.png'):
 d=f.read_bytes();assert int.from_bytes(d[16:20],'big')==int.from_bytes(d[20:24],'big')==2048
for f in (root/'SourceArt').glob('*.wav'):
 with wave.open(str(f)) as w:assert w.getnframes()>0
assert not {o['m'] for o in a}-models-{'Navy','Ice','Slate','Cyan','Gold','Lagoon','Hidden','Ceramic'}
assert len(a)==len({o['id'] for o in a})==933
print(collections.Counter(o['k'] for o in a))
for s in ('Bridge','Gate','Crane','West','East'):
 assert sum(o['k']=='Switch' and o['zone']==s for o in a)>=1
 assert any(o['id']==s for o in a)
for p in (root/'Tools').glob('*.py'):ast.parse(p.read_text(encoding='utf-8'))
assert len(ET.parse(root/'Preview/Tide.svg').findall('.//*[@class="frag"]'))==111
assert json.loads((root/'Tide.uproject').read_text())['Modules'][0]['Name']=='Tide'
assert len((root/'Source/Tide/TideLayout.inl').read_text().splitlines())==len(a)
print('Inventory OK')
