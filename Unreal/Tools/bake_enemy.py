"""From the repository root: blender -b --factory-startup --python-exit-code 1 -P Unreal/Tools/bake_enemy.py"""
import csv
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector, Quaternion

sys.path.insert(0, str(Path(__file__).resolve().parent))
from baked_mesh import export_mesh

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/Resources'
OUT = ROOT / 'Unreal/Content/Baked/Enemy'
OUT.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def load(path):
    before = set(scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0)
    return sorted(set(scene.objects) - before, key=lambda x:x.name)


def combine(objects):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = objects[0]
    for obj in objects:
        obj.select_set(True)
    bpy.ops.object.join()
    return objects[0]


def ue(v):
    # Character faces Blender -Y, local Unreal +X. His right is Blender -X.
    return (-100*v.y, -100*v.x, 100*v.z)


def orange(r,g,b):
    # Preserve skin and graphite, replace blue ceramic and bright metal.
    cool = max(g,b)
    if (cool > r*1.07 and cool > 90) or min(r,g,b)>185:
        return (min(255, int(91+.75*cool)), int(22+.37*cool), int(6+.085*cool))
    return (r,g,b)


body = load(ART/'Vex/Vex_LOD2.fbx')
rig, = [o for o in body if o.type=='ARMATURE']
mesh, = [o for o in body if o.type=='MESH']
source, = [o for o in load(ROOT/'Assets/Fractured/Motion/Vex_Motion.fbx') if o.type=='ARMATURE']
actions = {a.name.split('|')[-1]:a for a in bpy.data.actions}
gun = [o for o in load(ART/'Vesper/Vesper72.fbx') if o.type=='MESH']
mag, = [o for o in gun if o.name=='Magazine']
rifle = combine([o for o in gun if o!=mag])
emitter = combine([o for o in load(ART/'Shield/Models/Shield_Emitter.fbx') if o.type=='MESH'])
for name,obj,texture,rot in [
    ('Vesper',rifle,'Vesper/Vesper_BaseColor.png',-math.pi/2),
    ('Magazine',mag,'Vesper/Vesper_BaseColor.png',-math.pi/2),
    ('Shield',emitter,'Shield/Textures/Shield_Emitter_BaseColor.png',0)]:
    orientation = Quaternion((0,0,1),rot)
    export_mesh('Enemy/'+name,obj,[0],lambda _:None,lambda v:ue(orientation@Vector(v)),str(ART/texture))

# Include both endpoints of every loop, so Pose interpolation never crosses a cut.
# Ranges in HarborEnemy.cpp: 0-8, 9-21, 22-26, 27-32, 33-51, 52-67.
frames = [(name, last*i/steps) for name,last,steps in
          [('Idle',90,8), ('Walk',32,12), ('Aim',12,4), ('Fire',9,5),
           ('Reload',54,18), ('Death',45,15)] for i in range(steps+1)]
assert len(frames)==68
rows = {}
def sample(name,frame):
    source.animation_data.action = actions[name]
    scene.frame_set(int(frame),subframe=frame-int(frame))


def bone(name):
    return source.matrix_world @ source.pose.bones[name].matrix


def xyz(name):
    return bone(name).translation


sample('Aim',12)
hand_rest = bone('RightHand').to_quaternion()
chest_rest = bone('UpperChest').to_quaternion()
front = Vector((0,-1,0))
up = Vector((0,0,1))


def pose(index):
    name,frame = frames[index]
    sample(name,frame)
    # The motion file binds in a ready pose, the body binds in an A-pose.
    # Transfer absolute joint matrices, not Euler deltas from those rest poses.
    for joint in rig.pose.bones:
        joint.matrix = source.pose.bones[joint.name].matrix.copy()
        bpy.context.view_layer.update()
    assert (rig.matrix_world @ rig.pose.bones['RightHand'].head-xyz('RightHand')).length<.001
    hand = bone('RightHand').to_quaternion() @ hand_rest.inverted()
    chest = bone('UpperChest').to_quaternion() @ chest_rest.inverted()
    barrel = xyz('RightHand') + hand @ Vector((.037,-.174,.073))
    shield = xyz('UpperChest') + chest @ Vector((0,.176,.033))
    magazine = barrel.copy()
    if name=='Reload':
        weight = min(1,max(0,(frame-9)/7),max(0,(44-frame)/7))
        palm = xyz('LeftHand').lerp(xyz('LeftMiddleProximal'),.78)
        magazine = magazine.lerp(palm-hand@Vector((0,-.045,-.115)),weight)
    points = [barrel,hand@front,hand@up,magazine,shield,chest@front,chest@up]
    head = xyz('Head')
    points.extend([head+.015*up,head+.095*up,xyz('Chest'),xyz('UpperChest')+.04*up,
                   xyz('Hips'),xyz('Spine')+.028*up])
    for side in ['Left','Right']:
        for a,b in [('UpperArm','LowerArm'),('LowerArm','Hand'),('UpperLeg','LowerLeg'),
                    ('LowerLeg','Foot'),('Foot','Toes')]:
            points.extend([xyz(side+a),xyz(side+b)])
    row = [round(x,4) for p in points for x in ue(p)]
    assert len(row)==99 and all(math.isfinite(x) for x in row)
    rows[index]=row


export_mesh('Enemy/Vex',mesh,range(len(frames)),pose,ue,str(ART/'Vex/Vex_BaseColor.png'),tint=orange)
assert len(rows)==len(frames)
with (OUT/'Poses.csv').open('w',newline='') as f:
    csv.writer(f,lineterminator='\n').writerows(rows[i] for i in range(len(frames)))
weapon=json.loads((ART/'Weapons/Vesper72.json').read_text())
with (OUT/'Vesper72.csv').open('w',newline='') as f:
    writer=csv.writer(f,lineterminator='\n')
    writer.writerow([weapon[k] for k in ('rpm','magazine','reloadSeconds','range','head','arm','leg','abdomen')])
    writer.writerows(zip(weapon['metres'],weapon['damage']))
print('Enemy: 68 poses, 13 hit zones, 3 equipment meshes, Vesper72 profile')
