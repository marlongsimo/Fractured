# Convert Neo Harbor layout to ground-level navigation obstacles in Unity X/Z.
import csv,math
dims={r[0]:list(map(float,r[5:])) for r in list(csv.reader(open('Source/NeoHarbor/Masse.csv'),delimiter=';'))[1:]}
with open('Assets/Resources/NeoHarbor/Obstacles.txt','w') as f:
 for k,*args in csv.reader(open('Assets/Resources/NeoHarbor/Layout.csv')):
  x,y,h,a=map(float,args)
  u,v,w,U,V,W=dims[k]
  if k.startswith(('Sea','Rail','Skyline','Quay','Freighter','Gantry','Floor')) or W+h<.6 or h>1.9:continue
  if k=='Door_2':
   for sign in (-1,1):print(sign*1.35-0.15,y-.21,sign*1.35+.15,y+.21,3,file=f)
   continue
  c=math.cos(math.radians(a));s=math.sin(math.radians(a))
  xs,ys=zip(*[(-x-i*c+j*s,y+i*s+j*c) for i in (u,U) for j in (v,V)])
  print(*(round(z,3) for z in (min(xs),min(ys),max(xs),max(ys),W+h)),file=f)
 # Raised platforms and their supports
 for x in (-14,14):print(x-5,8,x+5,14,2,file=f)
