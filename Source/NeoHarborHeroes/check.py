"""Run blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P Source/NeoHarborHeroes/check.py"""
from pathlib import Path
import bpy, csv
files=sorted(Path(__file__).parent.rglob('*.fbx'))
counts={'Vex_LOD0':26184,'Vex_LOD1':19996,'Vex_LOD2':8944}
assert sorted(p.stem for p in files)==sorted([*counts,'Lyra_Harbor','Pulse_Harbor'])
for path in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    rig, = [o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    assert len(rig.data.bones)>=52
    if path.stem.startswith('Vex'):
        meshes=[o.data for o in bpy.context.scene.objects if o.type=='MESH']
        assert meshes and all(len(m.uv_layers)>=2 for m in meshes)
        tris=sum(sum(len(p.vertices)-2 for p in m.polygons) for m in meshes)
        assert tris==counts[path.stem] and len(rig.data.bones)==52
        print(path.stem, tris, 'triangles',len(rig.data.bones),'bones')
    else:
        with next(path.parent.glob('*_Clips.csv')).open() as f:
            expected={r['Clip']:float(r['LastFBX']) for r in csv.DictReader(f)}
        actual={a.name.split('|')[-1]:round(a.frame_range[1]-a.frame_range[0],2) for a in bpy.data.actions}
        print(path.stem,actual)
        assert len(expected)==16 and actual==expected,expected
