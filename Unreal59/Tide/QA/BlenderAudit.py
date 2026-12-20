"""Re-import every animated FBX independently. Run via Blender in background mode."""
import bpy, csv, io, contextlib
from pathlib import Path
src=Path(__file__).resolve().parents[1]
def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with contextlib.redirect_stdout(io.StringIO()):
        bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0)
    return list(bpy.data.armatures)
errors=[]
for hero in ['Vex','Pulse','Lyra']:
    folder=src/'HeroArt'/hero
    for rig in ['Body','FP']:
        arm,=read(folder/f'SK_{hero}_{rig}.fbx')
        bones={b.name for b in arm.bones}
        assert bpy.data.meshes and len(bones)>30
        count=0
        for row in csv.DictReader((folder/'Clips.csv').read_text().splitlines()):
            if row['Rig']!=rig:continue
            arm,=read(folder/rig/(row['Clip']+'.fbx'))
            dif=bones^{b.name for b in arm.bones}
            end=max(a.frame_range[1] for a in bpy.data.actions)
            if dif or abs(end-float(row['Last']))>.01:
                errors.append((hero,rig,row['Clip'],len(dif),end,row['Last']))
            count+=1
        print(hero,rig,len(bones),count,flush=True)
props=sorted((src/'HeroArt/Gear').glob('*.fbx'))+sorted((src/'SharedArt/Gear').glob('*.fbx'))+sorted((src/'SourceArt/Models').glob('*.fbx'))
for f in props:
    read(f)
    assert sum(len(mesh.polygons) for mesh in bpy.data.meshes)>0, f
print(len(props),'static FBX files inspected')
assert not errors,errors[:10]
