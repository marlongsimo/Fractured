"""Run from the project root with Blender 4.3.

blender -b --factory-startup --python-exit-code 1 -P Source/BodyMotion/check.py
"""
from pathlib import Path
import math
import re

import bpy

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[1] / "Assets"
RIGS = {"Vex": "Vex/Vex.fbx", "Lyra": "LyraRig/Models/Lyra.fbx",
        "Pulse": "PulseRig/Models/Pulse.fbx"}


def specification():
    text = (HERE / "README.md").read_text(encoding="utf-8")
    rows = re.findall(r"^\|\s*(\w+)\s*\|\s*(\d+)[–-](\d+)\s*\|", text, re.M)
    expected = {name: (int(start), int(end)) for name, start, end in rows}
    if len(rows) != 13 or len(expected) != 13:
        raise ValueError("Expected 13 distinct action rows in README.md")
    return expected


def import_rig(path):
    # Isolate action names and avoid the importer's default one-frame shift.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0.0, use_anim=True)
    rigs = [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]
    if len(rigs) != 1:
        raise ValueError(f"{path}: expected one armature, found {len(rigs)}")
    return {bone.name: bone.parent.name if bone.parent else None
            for bone in rigs[0].data.bones}


def check(hero, path, expected):
    reference = import_rig(ASSETS / "Resources" / path)
    motion = import_rig(ASSETS / "Fractured" / "Motion" / f"{hero}_Motion.fbx")
    errors = []
    for bone in sorted(reference.keys() | motion.keys()):
        if bone not in motion:
            errors.append(f"missing bone {bone}")
        elif bone not in reference:
            errors.append(f"extra bone {bone}")
        elif reference[bone] != motion[bone]:
            errors.append(f"{bone}: expected parent {reference[bone]}, got {motion[bone]}")
    scene = bpy.context.scene
    fps = scene.render.fps / scene.render.fps_base
    if not math.isclose(fps, 30, abs_tol=0.001):
        errors.append(f"expected 30 fps, got {fps:g}")
    seen = set()
    for action in bpy.data.actions:
        name = action.name.rsplit("|", 1)[-1]
        if name in seen:
            errors.append(f"duplicate action {name}")
        seen.add(name)
        if name not in expected:
            errors.append(f"unexpected action {action.name}")
            continue
        actual = tuple(action.frame_range)
        if any(abs(a - b) > 0.001 for a, b in zip(actual, expected[name])):
            errors.append(f"{action.name}: expected {expected[name]}, got {actual}")
    for missing in sorted(expected.keys() - seen):
        errors.append(f"missing action {missing}")
    print(f"{hero}: {len(motion)} bones, {len(seen)} takes, {fps:g} fps, {len(errors)} errors")
    return [f"{hero}: {msg}" for msg in errors]


if __name__ == "__main__":
    spec = specification()
    problems = []
    for hero, path in RIGS.items():
        problems.extend(check(hero, path, spec))
    if problems:
        raise RuntimeError("\n".join(problems))
    print("Body Motion: all take names, frame ranges and bone hierarchies match.")
