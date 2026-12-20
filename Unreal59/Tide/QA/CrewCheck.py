from pathlib import Path
import csv,collections
root=Path(__file__).resolve().parents[1]
src=root/'HeroArt'
checked=set((root/'QA/Roundtrip.log').read_text().splitlines())
for n,body in [('Vex',24),('Lyra',29),('Pulse',29)]:
 rows=list(csv.DictReader((src/n/'Clips.csv').open()))
 assert collections.Counter(r['Rig'] for r in rows)=={'Body':body,'FP':31}
 for row in rows:
  mode,name=row['Rig'],row['Clip']
  assert f"CLIP {n} {mode} {name} {row['Last']}" in checked,row
  assert row['FPS']=='30' and (src/n/mode/(name+'.fbx')).exists()
  if row['Frame']:assert 0<=int(row['Frame'])<=int(row['Last'])
 for r in ['Body','FP']:assert (src/n/('SK_'+n+'_'+r+'.fbx')).is_file()
 print(n,body,31)
assert len(list(src.rglob('*.fbx')))==196 and len(list((src/'Gear').glob('*.fbx')))==15
tex=list(src.rglob('*.png'))
assert len(tex)==48
for p in tex:
 d=p.read_bytes()
 assert int.from_bytes(d[16:20],'big')==int.from_bytes(d[20:24],'big')==({'Orion':256,'Surge':256,'Probe':512,'Sensor':1024,'Drone':1024,'Shield':1024}.get(p.stem.split('_')[1],2048)),p
print('OK: 175 clips, 6 rigs, 15 props, 48 textures')
