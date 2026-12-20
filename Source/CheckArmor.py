"""Blender import test for the three in-game LOD chains, independent of Unity."""
from pathlib import Path
import bpy

root=Path(__file__).resolve().parents[1]/'Assets/Resources'
for hero in ('Vex','Lyra','Pulse'):
    folder=root/'Vex' if hero=='Vex' else root/(hero+'Rig')/'Models'
    last=None
    for level in range(3):
        file=folder/(hero+('_LOD'+str(level) if level or hero=='Vex' else '')+'.fbx')
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(file))
        rig,=[obj for obj in bpy.context.scene.objects if obj.type=='ARMATURE']
        pose={b.name:(b.parent.name if b.parent else '',b.matrix_local.copy()) for b in rig.data.bones}
        if level==0:
            rest=pose
            assert {'Head','UpperChest','LeftToes','RightHand','LeftMiddleProximal','RightIndexProximal','RightLittleProximal','RightMiddleProximal'}<=pose.keys()
        assert pose.keys()==rest.keys(),file
        for name,(parent,matrix) in pose.items():
            assert parent==rest[name][0],name
            assert max(abs(v) for row in matrix-rest[name][1] for v in row)<.0002,(file,name)
        meshes=[obj for obj in bpy.context.scene.objects if obj.type=='MESH']
        assert meshes and all(obj.find_armature()==rig for obj in meshes),file
        assert all(len(obj.data.uv_layers)>=(2 if hero=='Vex' else 1) for obj in meshes)
        tris=sum(len(poly.vertices)-2 for obj in meshes for poly in obj.data.polygons)
        print(file.name,len(pose),'bones',tris,'triangles')
        assert last is None or tris<last
        last=tris
