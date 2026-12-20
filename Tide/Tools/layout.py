import os,json,collections,wave,math,struct
from pathlib import Path
os.chdir(Path(__file__).resolve().parents[1])
a=json.load(open('Tools/Base.json'))['items']
# k, material, position in source metres. North becomes +X, east becomes +Y.
def add(k,m,x,z,w,d,h,y=0,zone=None,id=None):
 a.append(dict(k=k,m=m,x=x,z=z,w=w,d=d,h=h,y=y,zone=zone or ('A' if x<-8 else 'B' if x>8 else 'Mid'),id=id or k+str(len(a)),t=int(d>w)))
for o in a:
 x,z=o['x'],o['z'];m=o['m']
 if o['k']=='Solid':
  if m.startswith('Cover') and abs(z)<30 and not (z in (-2,-8) and x<0):o['k']='Barrier'
  if m.startswith('Light_'):o['k']='Lamp'
  if m=='Rail_2':o['k']='Rail'
  if m=='Wall_1' and z in (9,-9):
   o.update(k='Panel',w=4,h=4,m='Ceramic',d=.26)
  if m.startswith('Container') and abs(z)==32:o['k']='Cargo'
  if o['k']!='Solid':o['zone']='A' if x<-8 else 'B' if x>8 else 'Mid'
# additional side panels between hardpoints, leave the central paths open
for s in [-1,1]:
 for t in [-1,1]:
  add('Panel','Ceramic',s*28,t*27,4,.26,4)
  add('Panel','Ceramic',s*10,t*20,.26,4,4)
  add('Rail','Rail_1',s*7.14,t*3,.22,2,1.1,4)
  add('Crate','Crate_1',s*23,t*34,1,1,1)
  add('Crate','Crate_3',s*22,t*34,1,1,1)
  add('Glass','Lagoon',s*8.52,t*30,.12,3,2.4,.5)
  add('Lamp','Light_2',s*13,t*15.8,1.8,.45,.32,3)
 # optional elevated floor outside objective
 add('Glass','Lagoon',s*29,-6 if s<0 else -1,4,4,.075,1.925,id='Deck'+('A' if s<0 else 'B'))
 # against a vertical face bordering a route
 add('Pipe','Cyan',s*13.72,7.5,.4,4,.38,1.28)
 add('Pipe','Cyan',s*13.72,-7.5,.4,4,.38,1.28)
 add('Pipe','Cyan',s*11.74,20,.4,4,.38,1.28)
 add('Bollard','Cover_3',s*8.5,26,3,.76,1.6,-1.54,id='West' if s<0 else 'East')
 add('Switch','Cyan',s*10,28,.62,.62,1.35,zone='West' if s<0 else 'East')
# fuse boxes attached near the terminals, one per principal system
for label,x,z in [('Crane',-18.32,7.5),('Gate',26.76,8),('Bridge',-6.75,1.5)]:
 add('Fuse','Gold',x,z,.56,.64,.8,1,zone=label)
# adjust B south glass landing, keep gate clear, avoid overlap with existing light and wall
for o in a:
 if o['id']=='DeckA':o.update(z=1,d=2)
 if o['id']=='DeckB':o.update(x=29.65,w=2.7,z=-1,d=4)
 if o['k']=='Glass' and abs(o['x'])==8.52:
  o.update(x=9.4 if o['x']>0 else -9.4,y=0,h=2.8)
 if o['k']=='Panel' and o['m']=='Ceramic' and o['id'].startswith('Panel') and int(o['id'][5:])>=874:
  for t in [-1,1]:
   add('Solid','Navy',o['x']+(0 if o['t'] else 2.12*t),o['z']+(2.12*t if o['t'] else 0),.24,.24,4.2)
# sheet IDs never depend on runtime spawn order
assert len({i['id'] for i in a})==len(a)
json.dump({'items':a},open('Tools/Tide.json','w'),indent=1)
with open('Source/Tide/TideLayout.inl','w') as f:
 for i in a:
  nums=[round(100*i[j],3) for j in ('z','x','y','d','w','h')]
  f.write('{"%s","%s","%s","%s",%s,%d},\n'%(i['id'],i['k'],i['m'],i['zone'],','.join(map(str,nums)),i['t']))
counts=collections.Counter(o['k'] for o in a)
print(len(a),counts)
print('Breakable',sum(counts[k] for k in ['Panel','Glass','Door','Crate','Barrier','Cargo','Rail','Lamp','Pipe','Fuse']))
for name,duration,hz in [('Alarm',.56,720),('Crack',.12,270),('GlassHit',.28,2480),('Vent',1.8,480)]:
 import random
 rng=random.Random(12)
 with wave.open('SourceArt/'+name+'.wav','w') as w:
  w.setparams((1,2,44100,0,'NONE',''))
  for j in range(int(duration*44100)):
   t=j/44100;f=t/duration
   v=math.sin(2*math.pi*hz*t)*(1 if name=='Alarm' else .23)+rng.uniform(-1,1)*(.02 if name=='Alarm' else .76)
   if name=='Alarm' and .32<f<.47:v=0
   w.writeframesraw(struct.pack('<h',int(22000*v*(1-f)**(1 if name in ['Alarm','Vent'] else 3))))
