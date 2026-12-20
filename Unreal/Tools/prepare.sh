#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
if [[ -f Unreal/Content/bundled.txt && ! -d Assets ]]; then
    exec python3 -B Unreal/Tests/verify.py
fi
if [[ -z "${BLENDER_BIN:-}" && -x /Applications/Blender.app/Contents/MacOS/Blender ]]; then
    BLENDER_BIN=/Applications/Blender.app/Contents/MacOS/Blender
fi
for stage in map arms enemy; do
    "${BLENDER_BIN:-blender}" -b --factory-startup --disable-autoexec --python-exit-code 1 -P "Unreal/Tools/bake_$stage.py"
done
python3 -B Unreal/Tests/verify.py
