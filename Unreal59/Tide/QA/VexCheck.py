"""Validate the VEX meshes and sample FBX poses in Blender 4.3.

blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P QA/VexCheck.py
Append -- /path/to/old/Vex to check both rigs against earlier SK_Vex_*.fbx files.
This is an offline mesh test. Animation playback in Unreal needs a separate test.
"""
import contextlib
import io
import sys
from pathlib import Path

import bpy
import numpy as np


VEX = Path(__file__).resolve().parents[1] / 'HeroArt/Vex'
POSES = {
    'Body': [('Aim', 12), ('Sprint', 6), ('CrouchWalk', 10), ('SelfHeal', 19)],
    'FP': [('Aim_Vesper72', 7), ('Insert_Surge', 13), ('Reload_Orion', 50)],
}


def read(path):
    with contextlib.redirect_stdout(io.StringIO()):
        bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0)
    objects = list(bpy.context.selected_objects)
    arm, = [obj for obj in objects if obj.type == 'ARMATURE']
    meshes = [obj for obj in objects if obj.type == 'MESH']
    return arm, meshes


def hierarchy(arm):
    return {b.name: b.parent.name if b.parent else None for b in arm.data.bones}


def bind_pose(arm):
    return {b.name: np.array(arm.matrix_world @ b.matrix_local) for b in arm.data.bones}


def vectors(items, field, size):
    data = np.empty(len(items) * size, dtype=np.float32)
    items.foreach_get(field, data)
    assert np.isfinite(data).all(), field
    return data.reshape((-1, size))


def positions(meshes):
    deps = bpy.context.evaluated_depsgraph_get()
    result = []
    for obj in meshes:
        posed = obj.evaluated_get(deps)
        transform = np.array(posed.matrix_world)
        coords = vectors(posed.data.vertices, 'co', 3)
        result.append(coords @ transform[:3, :3].T + transform[:3, 3])
    return np.concatenate(result)


def check_mesh(arm, obj):
    mesh = obj.data
    assert mesh.vertices and mesh.polygons and obj.find_armature() == arm, obj.name
    assert mesh.uv_layers.active and mesh.materials, obj.name
    uv = vectors(mesh.uv_layers.active.data, 'uv', 2)
    assert len(uv) == len(mesh.loops) and uv.min() >= -0.001 and uv.max() <= 1.001, obj.name
    assert np.ptp(uv, axis=0).min() > .001, obj.name
    groups = {g.index for g in obj.vertex_groups if g.name in arm.data.bones}
    for v in mesh.vertices:
        weights = [g.weight for g in v.groups if g.group in groups and g.weight > 0]
        assert len(weights) <= 8 and abs(sum(weights) - 1) < .001, (obj.name, v.index, weights)
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def check(rig, baseline):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    file = f'SK_Vex_{rig}.fbx'
    if baseline:
        old, meshes = read(baseline / file)
        parents, rest = hierarchy(old), bind_pose(old)
        old_size = np.ptp(positions(meshes), axis=0)
        bpy.ops.wm.read_factory_settings(use_empty=True)
    target, meshes = read(VEX / file)
    skeleton = hierarchy(target)
    assert len(skeleton) == {'Body': 53, 'FP': 41}[rig] and meshes
    triangles = sum(check_mesh(target, obj) for obj in meshes)
    if rig == 'Body':
        mesh, = meshes
        assert [m.name for m in mesh.data.materials] == ['HeroSurface', 'VexFace']
        face = [p for p in mesh.data.polygons if p.material_index == 1]
        assert len(face) > 4000
        assert all(12520 <= v < 17371 for p in face for v in p.vertices)
    base = positions(meshes)
    size = np.ptp(base, axis=0)
    assert size.min() > .05 and size.max() < (2.1 if rig == 'Body' else 1), size
    if baseline:
        assert parents == skeleton, (rig, 'bone hierarchy changed')
        for bone, matrix in bind_pose(target).items():
            np.testing.assert_allclose(matrix, rest[bone], atol=2e-5, rtol=0, err_msg=bone)
        assert np.all(abs(size - old_size) < .14), (rig, old_size, size)
    print(f'{rig}: {len(skeleton)} bones, {len(base)} vertices, {triangles} triangles, '
          f'rest dimensions {size.round(3)} m')
    for clip, frame in POSES[rig]:
        source, _ = read(VEX / rig / (clip + '.fbx'))
        assert hierarchy(source) == skeleton, clip
        bpy.context.scene.frame_set(frame)
        # Some animation FBX files include their starting pose as a rest pose.
        # Transfer evaluated joint matrices rather than copying local action curves.
        convert = target.matrix_world.inverted() @ source.matrix_world
        for bone in target.pose.bones:
            desired = convert @ source.pose.bones[bone.name].matrix
            parent = {}
            if bone.parent:
                parent = dict(parent_matrix=convert @ source.pose.bones[bone.parent.name].matrix,
                              parent_matrix_local=bone.parent.bone.matrix_local)
            bone.matrix_basis = bone.bone.convert_local_to_pose(
                desired, bone.bone.matrix_local, invert=True, **parent)
        bpy.context.view_layer.update()
        for bone in target.pose.bones:
            np.testing.assert_allclose(np.array(bone.matrix),
                                       np.array(convert @ source.pose.bones[bone.name].matrix),
                                       atol=.002, rtol=0, err_msg=bone.name)
        posed = positions(meshes)
        extent = np.ptp(posed, axis=0)
        delta = np.linalg.norm(posed - base, axis=1).max()
        assert .001 < delta < 3 and extent.max() < 3, (clip, extent, delta)
        print(f'  {clip}@{frame}: extent {extent.round(3)} m, max travel {delta:.3f} m')


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for key in POSES:
        check(key, Path(args[0]).resolve() if args else None)
