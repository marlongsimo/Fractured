"""Reassemble Neo Harbor from the Unity project's source layout; no Unity installation."""
import csv, math, sys, struct, wave
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from baked_mesh import ROOT,export_mesh

art=ROOT.parents[2]/'Assets/Resources'
harbor=art/'NeoHarbor'
bpy.ops.wm.read_factory_settings(use_empty=True)
rows=list(csv.reader((harbor/'Layout.csv').read_text().splitlines()))
assert len(rows)==492
modules={}
for key in sorted({r[0] for r in rows}):
    before=set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(harbor/'Models'/(key+'.fbx')))
    obj,=[o for o in set(bpy.context.scene.objects)-before if o.type=='MESH']
    tmp=export_mesh('Map/tmp',obj,[0],lambda _:None,lambda v:(v.y*100,-v.x*100,v.z*100),
                    harbor/'Textures'/'Harbor_BaseColor.png')
    data=tmp.read_bytes()
    magic,n,i,_=struct.unpack_from('<4sIII',data)
    modules[key]=(np.frombuffer(data,'<i4',i,16),data[16+4*i:16+4*i+3*n],
                  np.frombuffer(data,'<f4',n*3,16+4*i+3*n).reshape(n,3))
    tmp.unlink()
assert len(modules)==33
for solid,label in [(True,'World'),(False,'Backdrop')]:
    faces,colors,points=[],[],[]
    base=0
    for key,*numbers in rows:
        if solid==(key in ('Freighter','Sea') or key.startswith('Skyline')): continue
        x,y,z,yaw=map(float,numbers)
        c,s=math.cos(math.radians(yaw)),math.sin(math.radians(yaw))
        idx,col,verts=modules[key]
        p=verts@np.array([[c,s,0],[-s,c,0],[0,0,1]])+[100*y,-100*x,100*z]
        faces.append(idx+base)
        points.append(p)
        colors.append(col)
        base+=len(verts)
    indices=np.concatenate(faces).astype('<i4')
    assert 0<base<1000000
    with (ROOT/'Map'/(label+'.fhm')).open('wb') as f:
        f.write(struct.pack('<4sIII',b'FHM1',base,len(indices),1))
        f.write(indices.tobytes())
        f.write(b''.join(colors))
        f.write(np.concatenate(points).astype('<f4').tobytes())
    print(label,len(points),'placements',base,'vertices',len(indices)//3,'triangles')
audio=ROOT/'Audio'
audio.mkdir(exist_ok=True)
for cue in ('shot_vesper_1','reload','crit','ping','shield_break','shield_hit','impact','jump','land','step'):
    with wave.open(str(art/'Audio'/(cue+'.wav')),'rb') as wav:
        assert wav.getnchannels()==1 and wav.getsampwidth() in (2,3) and wav.getcomptype()=='NONE'
        pcm=wav.readframes(wav.getnframes())
        if wav.getsampwidth()==3:
            pcm=np.frombuffer(pcm,'u1').reshape(-1,3)[:,1:].tobytes()
        (audio/(cue+'.pcm')).write_bytes(struct.pack('<I',wav.getframerate())+pcm)
