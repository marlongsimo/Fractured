"""Small fixed-topology clip cache for the UE comparison build. Coordinates in centimetres."""
import bpy
import struct
import numpy as np
from pathlib import Path
from mathutils import Vector
from functools import lru_cache

ROOT=Path(__file__).resolve().parents[1]/'Content'/'Baked'

@lru_cache(maxsize=3)
def pixels(path):
    img=bpy.data.images.load(str(path),check_existing=True)
    w,h=img.size
    raw=np.empty(w*h*4,dtype=np.float32)
    img.pixels.foreach_get(raw)
    c=np.clip(raw.reshape(h,w,4)[:,:,:3],0,1)
    return np.rint(255*np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)).astype('u1')

def export_mesh(name,obj,frames,pose,convert,texture,*,tint=None):
    """FHM1: counts, triangle indices, RGB8 per split vertex, then XYZ float32 frames."""
    path=ROOT/(name+'.fhm')
    path.parent.mkdir(parents=True,exist_ok=True)
    frames=list(frames)
    assert frames
    with path.open('wb') as out:
        for index,frame in enumerate(frames):
            pose(frame)
            bpy.context.view_layer.update()
            ref=obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
            mesh=ref.to_mesh()
            try:
                mat=ref.matrix_world
                if not index:
                    mesh.calc_loop_triangles()
                    count=len(mesh.vertices)
                    uv=mesh.uv_layers.active
                    image=pixels(str(Path(texture).resolve())) if texture else None
                    split={}
                    triangles=[]
                    colors=[]
                    # Unreal uses clockwise winding. Account for handedness and mirrored FBX nodes.
                    origin=np.array(convert(mat.translation))
                    basis=np.array([np.array(convert(mat@Vector(row)))-origin for row in np.eye(3)])
                    reverse=np.linalg.det(basis)>0
                    for tri in mesh.loop_triangles:
                        face=[]
                        for loop in tri.loops:
                            vi=mesh.loops[loop].vertex_index
                            col=(192,196,202)
                            if image is not None and uv:
                                u,v=uv.data[loop].uv
                                h,w=image.shape[:2]
                                col=tuple(map(int,image[min(h-1,max(0,int(v*h))),min(w-1,max(0,int(u*w)))]))
                            key=(vi,col)
                            if key not in split:
                                split[key]=len(split)
                                colors.append(tint(*col) if tint else col)
                            face.append(split[key])
                        triangles.extend(face[::-1] if reverse else face)
                    ids=np.array([k[0] for k in split],dtype=int)
                    assert 0<len(ids)<1000000 and len(triangles)>0
                    out.write(struct.pack('<4sIII',b'FHM1',len(ids),len(triangles),len(frames)))
                    out.write(np.asarray(triangles,dtype='<u4').tobytes())
                    out.write(np.clip(colors,0,255).astype('u1').reshape(len(ids),3).tobytes())
                assert len(mesh.vertices)==count
                points=np.asarray([convert(mat@v.co) for v in mesh.vertices],dtype='<f4')[ids]
                assert points.shape==(len(ids),3) and np.isfinite(points).all()
                out.write(points.tobytes())
            finally:
                ref.to_mesh_clear()
    return path
