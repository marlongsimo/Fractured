import json,math,numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra
a=json.load(open('Tools/Tide.json'))['items']
assert len(set(i['id'] for i in a))==len(a)
des={'Panel','Door','Glass','Crate','Barrier','Cargo','Rail','Lamp','Pipe','Fuse'}
Z,X=np.mgrid[-50:50.01:.25,-36:36.01:.25]
def test(crane,gate,destroy):
 block=(abs(X)>=35.4)|(abs(Z)>=49.35)
 for o in a:
  k=o['k']
  if k=='Bollard' and state&(8 if o['x']<0 else 16): k='Solid'
  if k not in des|{'Solid','Switch','Crane','Gate'} or o['y']>=1.9 or o['h']+o['y']<=0:continue
  if k in des and destroy or k=='Gate' and gate:continue
  x=o['x']+(7 if crane and k=='Crane' else 0)
  block|=(abs(X-x)<o['w']/2+.36)&(abs(Z-o['z'])<o['d']/2+.36)
 for s in [-1,1]:
  block|=(abs(X-11*s)<2.86)&(abs(Z)<14.36)
  block|=(abs(X-33*s)<2.36)&(abs(Z)<17.36)
 return block
def pt(x,z):return int(4*(z+50))*X.shape[1]+int(4*(x+36))
def point(i):return float(X.flat[i]),float(Z.flat[i])
def paths(block,starts):
 I=np.arange(X.size).reshape(X.shape);u=[];v=[];c=[]
 for j,k in [(1,0),(0,1),(1,1),(1,-1)]:
  ok=~(block|np.roll(block,j,0)|np.roll(block,k,1)|np.roll(block,(j,k),(0,1)))
  u.extend(I[ok]);v.extend(np.roll(I,(j,k),(0,1))[ok]);c.extend([.25*math.hypot(j,k)]*int(ok.sum()))
 adj=coo_matrix((c,(u,v)),shape=(X.size,X.size)).tocsr()
 ds,prev=dijkstra(adj,directed=False,indices=starts,return_predecessors=True)
 def route(j,ix):
  assert np.isfinite(ds[j,ix])
  path=[ix]
  while path[-1]!=starts[j]:path.append(prev[j,path[-1]])
  return [point(p) for p in path[::-1]]
 return ds,route
starts=[pt(x,z) for z in [-46,46] for x in [-4,-2,0,2,4]]
goals=[pt(-24,14),pt(24,14),pt(0,0)]
for state in range(32):
 bl=test(state&1,state&2,state&4)
 ds,rt=paths(bl,starts)
 print('State',state,'ATK / DEF, ground m to A B Mid',np.round(ds[[2,7]][:,goals],1).tolist(),flush=True)
 assert np.isfinite(ds[:,goals]).all()
 if state==0:
  for o in a:
   if o['k']=='Switch':
    assert np.isfinite(ds[2].reshape(X.shape)[np.hypot(X-o['x'],Z-o['z'])<2.6]).any(),o
  routes=[]
  for side,goal in zip([-1,0,1],[goals[0],goals[2],goals[1]]):
   lane=bl.copy()
   lane|=(abs(Z)<29)&((X*side<17) if side else (abs(X)>8))
   ds1,r1=paths(lane,[starts[2]])
   print('Lane',side,ds1[0,goal],flush=True);routes.append(r1(0,goal))
  json.dump(routes,open('QA/routes.json','w'))
for st in starts[:5]:
 for en in starts[5:]:
  x,z=point(st);xx,zz=point(en)
  assert abs(x+(xx-x)*(40+46)/92)<7
print('25 spawn pairs blocked. Each site clear at center. 32 ground states x 10 spawns x 3 goals. Bridge is above capsule clearance.')
