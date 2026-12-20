"""From the repository root: blender -b --python-exit-code 1 -P Unreal/Tools/bake_arms.py"""
from pathlib import Path
import math
import sys
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from baked_mesh import export_mesh

RES = HERE.parents[1] / 'Assets/Resources'
OUT = HERE.parent / 'Content/Baked/Arms'
AXES = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, 1)))
PARTS = ('Arms', 'Cuff_L', 'Cuff_R', 'WristLight_L', 'WristLight_R')
# First eight samples are the authored Vesper ADS clip. Reload at 30 Hz.
FRAMES = range(8 + 61)


def centimetres(v):
    return tuple((AXES @ v) * 100)


def key(matrix):
    # The basis swap reverses handedness. Conjugate rotations as well.
    q = (AXES @ matrix.to_3x3() @ AXES).to_quaternion().normalized()
    return (*centimetres(matrix.translation), q.x, q.y, q.z, q.w)


def ramp(t, a, b):
    return min(1., max(0., (t-a)/(b-a)))


def smooth(t, a, b):
    u = ramp(t, a, b)
    return u*u*(3-2*u)


def clip(t):
    if .2 < t < .37:
        return .2 + .28*ramp(t, .2, .37)
    if .37 <= t < .54:
        return .48 + .05*ramp(t, .37, .54)
    if .54 <= t < .8:
        return .53 + .27*ramp(t, .54, .8)
    return t


def rotation(axis, degrees):
    return Matrix.Rotation(math.radians(degrees), 4, axis)


def align(bone, origin, old, new):
    turn = old.rotation_difference(new).to_matrix().to_4x4()
    bone.matrix = Matrix.Translation(origin) @ turn @ Matrix.Translation(-origin) @ bone.matrix
    bpy.context.view_layer.update()


def reach(goal, belt, twist):
    shoulder, elbow, wrist = [bones['Left'+n] for n in ('UpperArm','LowerArm','Hand')]
    root = shoulder.head.copy()
    upper = elbow.head-root
    ray = goal-root
    a, b = upper.length, (wrist.head-elbow.head).length
    d = max(abs(a-b)+.0001, min(a+b-.0001, ray.length))
    along = (d*d+a*a-b*b)/(2*d)
    side = (upper-upper.project(ray)).normalized()
    pole = Vector((-.6,-.35,-1))
    side = side.slerp((pole-pole.project(ray)).normalized(), min(1., 4*belt))
    joint = ray.normalized()*along + side*math.sqrt(max(0, a*a-along*along))
    palm = twist @ wrist.matrix
    align(shoulder, root, upper, joint)
    align(elbow, elbow.head.copy(), wrist.head-elbow.head, goal-elbow.head)
    palm.translation = wrist.head
    wrist.matrix = palm
    bpy.context.view_layer.update()


def pose(i):
    reload = i >= 8
    t = (i-8)/60 if reload else 0
    phase = clip(t)
    f = 156 + 60*phase if reload else 148+i
    scene.frame_set(int(f), subframe=f-int(f))
    lift = math.sin(math.pi*phase)
    view = rotation('Z', 10*lift) @ rotation('X', 24*lift)
    socket = view @ scene.objects['WeaponSocket'].matrix_world
    rifle = socket @ Matrix.Translation((0,.116,.073))
    target = view @ scene.objects['MagazineTarget'].matrix_world
    mag = target @ seated
    if .27 < t < .8:
        flick = ramp(t,.27,.41)**2*(1-smooth(t,.41,.51))
        belt = smooth(t,.405,.515)*(1-smooth(t,.54,.668))
        present = smooth(t,.54,.64)*(1-smooth(t,.66,.755))
        start = view @ bones['LeftHand'].head
        goal = start + Vector((-.155,.026,.068))*flick
        goal = goal.lerp(Vector((-.218,.13,-.58)),belt) + Vector((-.085,.012,.018))*present
        twist = rotation('Y', 24*flick-12*belt-14*present)
        reach(view.inverted() @ goal, belt, view.inverted() @ twist @ view)
        release = smooth(t,.355,.399)*(1-smooth(t,.49,.54))
        for name, relaxed in fingers.items():
            bone = bones[name]
            bone.matrix_basis = bone.matrix_basis.lerp(relaxed, release)
        bpy.context.view_layer.update()
        mag = Matrix.Translation(view @ bones['LeftHand'].head) @ twist @ Matrix.Translation(-start) @ mag
    # The lift belongs to the whole assembly, including animated arm geometry.
    global camera
    camera = view
    return key(rifle) + key(mag)


bpy.ops.wm.read_factory_settings(use_empty=True)
for path in ('Vex_FP/Models/Vex_FP_Arms_Motion.fbx', 'Vesper/Vesper72.fbx'):
    bpy.ops.import_scene.fbx(filepath=str(RES / path), anim_offset=0)
scene = bpy.context.scene
armature = scene.objects['Armature']
bones = armature.pose.bones
scene.frame_set(0)
fingers = {b.name:b.matrix_basis.copy() for b in bones['LeftHand'].children_recursive}
scene.frame_set(143)
mount = rotation('Z',90)
origin = scene.objects['WeaponSocket'].matrix_world @ Matrix.Translation((0,.116,.073))
magazine = scene.objects['Magazine']
pivot = mount @ magazine.matrix_world.translation
seated = scene.objects['MagazineTarget'].matrix_world.inverted() @ origin @ Matrix.Translation(pivot)
OUT.mkdir(parents=True, exist_ok=True)
keys = [pose(i) for i in FRAMES]
assert all(abs(a-b)<.001 for a,b in zip(keys[0],keys[-1])), "Reload must return to the hip socket"
with (OUT / 'Sockets.csv').open('w', encoding='ascii') as out:
    for row in keys:
        out.write(','.join(f'{v:.7f}' for v in row)+'\n')

for name in PARTS:
    export_mesh('Arms/'+name, scene.objects[name], FRAMES, pose,
                lambda p: centimetres(camera @ p), str(RES/'Vex_FP/Textures/Vex_FP_Arms_BaseColor.png'))
for name in ('Chassis','Trigger','Optic','Bolt','Magazine'):
    def convert(p):
        return centimetres(mount @ p - (pivot if name=='Magazine' else Vector()))
    export_mesh('Arms/'+name, scene.objects[name], [0], lambda i:None, convert,
                str(RES/'Vesper/Vesper_BaseColor.png'))

# A small star-shaped flame. Geometry points down Blender +Y, then Unreal +X.
points = [(0,0,0),(0,.155,0)]
faces = []
for i in range(12):
    a = math.tau*i/12
    radius = .018 if i%2 else .052
    points.append((radius*math.cos(a),.035,radius*math.sin(a)))
    j = (i+1)%12
    faces.extend([(0,i+2,j+2), (1,j+2,i+2)])
flame = bpy.data.meshes.new('Flash')
flame.from_pydata(points,[],faces)
obj = bpy.data.objects.new('Flash',flame)
scene.collection.objects.link(obj)
export_mesh('Arms/Flash', obj, [0], lambda i:None, centimetres, None, tint=lambda *_:(255,197,72))
