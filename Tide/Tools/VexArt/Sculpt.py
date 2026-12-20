"""Rebuild Vex from the original Crew11 SK_Vex_Body.fbx (pass after --)."""
import sys, random, math
from math import sin,cos,pi,exp
from pathlib import Path
import bpy,bmesh
import numpy as np
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(Path(sys.argv[sys.argv.index('--')+1]).resolve()))
o=bpy.data.objects['SK_Vex_Body']
m=o.data
assert len(m.vertices)==19615, 'Use the original Crew11 input'
m.materials.append(bpy.data.materials.new('VexFace'))
bm=bmesh.new()
bm.from_mesh(m)
bm.verts.ensure_lookup_table()
verts=list(bm.verts)
uv=bm.loops.layers.uv.active
deform=bm.verts.layers.deform.active
random.seed(81)
# Retain the scalp and cropped temples. Replace eyebrows and the parallel quiff.
bmesh.ops.delete(bm,geom=verts[17593:17653]+verts[17875:17935]+verts[18223:19231],context='VERTS')
def gauss(x,c,w):return exp(-((x-c)/w)**2)
def project(x,y,z):
    # Landmark constraints in centimetres, from chin to the hairline.
    v=np.interp(z,[158.56,159.76,161.55,163.36,164.5,165.5,166.4,169.92,171.1,174.8,182],
        [1194,1104,1005,889,818,746,684,413,340,85,12])
    width=np.interp(z,[158.56,160,161.5,163.5,166.4,169.75,174.8,182],[45,52,60,67,68,71,69,55])
    dx=min(446,abs(x)*width)
    if y>-3.7: dx=min(470,dx+(y+3.7)*11)
    if y>0:dx=462
    return ((627+math.copysign(dx,x))/1254,1-v/1254)
for v in verts[12520:17371]:
    x,y,z=v.co
    p=abs(x)
    for l in v.link_loops:
        l.face.material_index=1
        l[uv].uv=project(x,y,z)
    # Stronger jaw and cheek planes. Rebuild nasal wings, orbital rim and lower lip.
    w=max(0,min(1,-y/4))
    x*=1+-.08*gauss(z,161.8,2.6)+.018*gauss(z,167,1.3)
    y-=w*(.32*gauss(z,161,2)*gauss(p,0,4.7)+.31*gauss(p,4.4,1.7)*gauss(z,167,1.7)
          +.17*gauss(z,171+.17*(p-2),.6)*gauss(p,3,2)
          +.37*gauss(z,169.75,.53)*gauss(p,3.15,1.15)
          +.45*gauss(z,165.78,.53)*gauss(p,1.26,.51)
          +.18*gauss(z,162.92,.31)*gauss(p,0,2.1))
    z-=w*.7*gauss(z,166.92,1.27)*gauss(p,0,1.6)
    v.co=(x,y,z)
# Extend the graphite underlayer up to meet the jaw.
for v in verts[360:432]:
    for l in v.link_loops:
        l[uv].uv=(.25+v.co.x*.012,.57+(v.co.z-147)*.007)
for v in verts[17935:18223]:
    x,y,z=v.co
    v.co=(x*.98,y*.96,z-max(0,z-176)*.32)
for v in verts[19231:19615]:
    v.co.x*=.95
def vertex(co,bone):
    v=bm.verts.new(co)
    v[deform][o.vertex_groups[bone].index]=1.
    return v
def strip(rings,center,extent,smooth=True):
    n=len(rings[0])
    faces=[]
    for i,(a,b) in enumerate(zip(rings,rings[1:])):
        for j in range(n):
            k=(j+1)%n
            f=bm.faces.new((a[j],a[k],b[k],b[j]))
            f.smooth=smooth
            for l,u,t in zip(f.loops,[j,j+1,j+1,j],[i,i,i+1,i+1]):
                l[uv].uv=(center[0]+extent[0]*(u/n-.5),center[1]+extent[1]*(t/(len(rings)-1)-.5))
            faces.append(f)
    for row in [rings[0][::-1],rings[-1]]:
        f=bm.faces.new(row)
        for j,l in enumerate(f.loops):
            a=2*pi*j/n
            l[uv].uv=(center[0]+.01*cos(a),center[1]+.01*sin(a))
        faces.append(f)
    bmesh.ops.recalc_face_normals(bm,faces=faces)
def lock(path,r,n=8,steps=12):
    a,b,c,d=map(Vector,path)
    rings=[]
    for i in range(steps+1):
        t=i/steps;s=1-t
        center=s**3*a+3*s*s*t*b+3*s*t*t*c+t**3*d
        tangent=(s*s*(b-a)+2*s*t*(c-b)+t*t*(d-c)).normalized()
        side=tangent.cross(Vector((1,0,0))).normalized()
        across=side.cross(tangent)
        radius=r*(.57+.56*sin(t*pi))*(1-t**3)+.008
        row=[]
        for j in range(n):
            u=2*pi*j/n+t*.65
            row.append(vertex(center+radius*(across*cos(u)+side*.66*sin(u)),'Head'))
        rings.append(row)
    strip(rings,(.25,.126),(.12,.15))
rand=random.uniform
for i in range(14):
    x=i-6.5
    k=abs(x)/6.5
    lift=rand(-1,1)-2.4*k
    y=-8.15+4*k*k
    path=[(x,y+.6,174.8+rand(-.6,.6)),(x-rand(.25,2.3),y-rand(3,5.3),178+rand(-1,1)),
          (x+rand(1.7,3.8),y-2.1,185.2+lift),(x+rand(2,4.1),y+rand(2,6),182.4+lift)]
    lock(path,rand(1.05,1.49))
    for j in range(5):
        q=rand(-.65,.65)
        lock([(a+q,b+dy,c+dz) for (a,b,c),dy,dz in zip(path,[.1,-1.1,-.8,rand(-1,1)],[0,0,1.15,rand(.3,1.6)])],rand(.065,.24),5,10)
for side in [-1,1]:
    for j in range(7):
        x=side*(6.4+rand(-.35,.35))
        y=-5+j*1.35
        lock([(x,y,171.8+rand(-.8,2)),(x*1.29,y-1,177),(x*1.26,y+1,180),(x*.95+1,y+4,181+rand(-1,1))],1.05)
for x,z in [(-2.6,172.4),(-2.1,173.6),(-4.3,173.4),(.7,173.7),(-1.5,173)]:
    lock([(x+2,-9,180),(x+1,-14,177),(x-1.7,-13,175),(x,-9.6+.1*abs(x),z)],.24,7)
# Layered transceiver and recessed cyan status light on the left ear.
steel=(.75,.625)
dark=(.25,.625)
light=(.25,.375)
def bezel(center,r,deep,color,bone='Head',sides=8):
    rings=[]
    for h,scale in [(-1,.8),(-.54,1),(.62,1),(1,.81)]:
        row=[]
        for i in range(sides):
            a=2*pi*(i+.5)/sides
            off=Vector((cos(a)*r[0]*scale,-h*deep,sin(a)*r[1]*scale))
            row.append(vertex(Vector(center)+off,bone))
        rings.append(row)
    strip(rings,color,(.068,.052),False)
bezel((7.92,-1.52,167.3),(1.04,1.57),.65,dark)
bezel((7.94,-2.1,167.3),(.92,1.42),.34,steel)
bezel((7.94,-2.42,167.3),(.56,1.1),.18,dark)
bezel((7.94,-2.61,167.3),(.23,.89),.06,light)
for side in [-1,1]:
    for x,z,y in [(3.1,142,-13.47),(10.1,145.52,-13.45),(3.1,134.25,-13.31)]:
        bezel((x*side,y,z),(.32,.32),.24,steel,'UpperChest')
        bezel((x*side,y-.235,z),(.16,.16),.042,dark,'UpperChest',6)
bm.to_mesh(m)
bm.free()
m.update()
if m.has_custom_normals:
    bpy.context.view_layer.objects.active=o
    bpy.ops.mesh.customdata_custom_splitnormals_clear()
bpy.ops.export_scene.fbx(filepath=str(root/'HeroArt/Vex/SK_Vex_Body.fbx'),bake_anim=False,add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL')
