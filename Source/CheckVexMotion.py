"""blender -b --factory-startup --python-exit-code 1 -P Source/CheckVexMotion.py"""
import csv
import math
from pathlib import Path

import bpy

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
PACKAGE = ASSETS / "Fractured" / "VexMotion02"
LOOPS = {"WalkBackward", "StrafeLeft", "StrafeRight", "CrouchIdle", "CrouchWalk", "AirLoop"}
GRIPS = {"Grip_Spark", "Grip_Rift", "Grip_Vesper72"}
NAMES = LOOPS | GRIPS | {"Dash", "SelfHeal"}


def check(condition, message):
    if not condition:
        raise ValueError(message)


def timing():
    clips = {}
    events = {}
    with (PACKAGE / "Vex_Clips.csv").open(encoding="utf-8-sig", newline="") as src:
        for row in csv.DictReader(src):
            name = row["Clip"]
            first, last, cut, fps = (float(row[k]) for k in ("First", "LastFBX", "LastUnity", "FPS"))
            check(fps == 30 and first == 0 and first < cut <= last, f"{name}: frame bounds")
            check((last, cut) == (6, 5.1) if name == "Dash" else last == cut, f"{name}: Unity cut")
            check(math.isclose(float(row["Seconds"]), (cut-first)/fps, abs_tol=1e-6), f"{name}: duration")
            check(row["Loop"] == str(int(name in LOOPS)), f"{name}: loop flag")
            layer = ("AdditiveArms", "0") if name in GRIPS else ("Body", "")
            check((row["Layer"], row["ReferenceFrame"]) == layer, f"{name}: layer/reference")
            bounds = first, last
            check(clips.setdefault(name, bounds) == bounds, f"{name}: inconsistent CSV frames")
            if row["Event"]:
                event = name, row["Event"]
                frame = float(row["EventFrame"])
                check(event not in events and first <= frame <= cut, f"{event}: duplicate or out of range")
                check(math.isclose(float(row["EventSeconds"]), (frame-first)/fps, abs_tol=1e-6), f"{event}: time")
                events[event] = frame
    check(clips.keys() == NAMES, f"CSV clip mismatch: {NAMES.symmetric_difference(clips)}")
    expected = {("Dash", "DashStart"): 0, ("Dash", "DashDrive"): 2, ("Dash", "DashEnd"): 5.1,
                ("SelfHeal", "ChestContact"): 14, ("SelfHeal", "Heal"): 19, ("SelfHeal", "Release"): 24}
    for clip in LOOPS - {"CrouchIdle", "AirLoop"}:
        expected[clip, "LeftFoot"] = 0
        expected[clip, "RightFoot"] = clips[clip][1] / 2
    check(events == expected, f"Unexpected CSV event markers: {events}")
    print(f"CSV: {len(clips)} clips, {len(events)} event timings. Dash ends at FBX 6, Unity 5.1.")
    return clips


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), anim_offset=0.0, use_anim=True)
    rigs = [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]
    check(len(rigs) == 1, f"{path}: expected one armature")
    rig = rigs[0]
    bones = rig.data.bones
    check(len(bones) == 52, f"{path.name}: {len(bones)} bones instead of 52")
    parents = {bone.name: bone.parent.name if bone.parent else None for bone in bones}
    rest = {bone.name: rig.matrix_world @ bone.matrix_local for bone in bones}
    return rig, parents, rest


def check_body(path, parents, rest):
    _, actual, reference = load(path)
    check(actual == parents, f"{path.name}: different bone names or parents")
    distance = max((reference[k].translation-rest[k].translation).length for k in rest)
    deviation = max(abs(reference[k][i][j]-rest[k][i][j]) for k in rest for i in range(3) for j in range(3))
    print(f"{path.name}: 52 parents match, max rest error {distance:.8f} m, basis {deviation:.8f}")
    check(distance < .0001 and deviation < .0001, f"{path.name}: bind transforms differ")


def run():
    clips = timing()
    rig, parents, rest = load(PACKAGE / "Vex_Motion02.fbx")
    scene = bpy.context.scene
    check(math.isclose(scene.render.fps / scene.render.fps_base, 30, abs_tol=.001), "Expected 30 fps")
    seen = set()
    for action in bpy.data.actions:
        name = action.name.rsplit("|", 1)[-1]
        check(name in clips and name not in seen, f"Unexpected or duplicate take {action.name}")
        seen.add(name)
        first, last = clips[name]
        check(all(abs(a-b) < .001 for a, b in zip(action.frame_range, (first, last))),
              f"{name}: expected {first}-{last}, got {tuple(action.frame_range)}")
        rig.animation_data.action = action
        scene.frame_set(int(first))
        initial = {bone.name: bone.matrix.copy() for bone in rig.pose.bones}
        scene.frame_set(int(last))
        if name in LOOPS:
            error = max(abs(bone.matrix[i][j]-initial[bone.name][i][j])
                        for bone in rig.pose.bones for i in range(3) for j in range(4))
            check(error < .0001, f"{name}: loop boundary error {error}")
        if name in GRIPS:
            check(any((bone.matrix.translation-initial[bone.name].translation).length > .0001
                      for bone in rig.pose.bones), f"{name}: unchanged grip")
    check(seen == NAMES, f"Missing FBX takes: {NAMES-seen}")
    for model in ("Vex.fbx", "Vex_LOD0.fbx"):
        check_body(ASSETS / "Resources" / "Vex" / model, parents, rest)
    print("Vex Motion 02 passed: 11 takes, 30 fps, 6 loops, 3 grips, 2 body rigs.")


if __name__ == "__main__":
    run()
