#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
[[ $(uname -m) == arm64 ]]
{
    echo '### Fractured UE 0.1.0 · GitHub Mac'
    echo '~~~'
    sw_vers
    uname -m
    sysctl hw.memsize hw.ncpu
    df -h .
    xcodebuild -version
    xcrun --find metal || echo 'Metal compiler unavailable'
    echo '~~~'
} | tee -a "$GITHUB_STEP_SUMMARY"
cat > "$work/metal.swift" <<'SWIFT'
import Metal
print("Metal device = " + (MTLCreateSystemDefaultDevice()?.name ?? "none"))
SWIFT
xcrun swift "$work/metal.swift" | tee -a "$GITHUB_STEP_SUMMARY"
printf '#include <metal_stdlib>\nkernel void probe() {}\n' > "$work/probe.metal"
if xcrun -sdk macosx metal -c "$work/probe.metal" -o "$work/probe.air"; then
    echo 'Metal shader compiler OK' | tee -a "$GITHUB_STEP_SUMMARY"
else
    echo '::warning::Metal shader compiler failed'
fi
# Only use precomputed content. Keep the current checkout's C++ and scripts.
unzip -q Media/Fractured-UE-0.1.0-Mac-Build.zip 'Fractured-UE-0.1.0/Unreal/Content/*' -d "$work"
mkdir -p Unreal/Content
cp -R "$work/Fractured-UE-0.1.0/Unreal/Content/." Unreal/Content/
bash Unreal/Tests/check.sh
echo 'Combat rules, content and simulated packaging tests passed.' | tee -a "$GITHUB_STEP_SUMMARY"
mkdir "$work/fixture"
echo 'Disk image test only' > "$work/fixture/check.txt"
hdiutil create -quiet -size 10m -volname Test -srcfolder "$work/fixture" -format UDZO -fs HFS+ "$work/check.dmg"
hdiutil verify "$work/check.dmg"
echo 'Temporary disk image verified.' | tee -a "$GITHUB_STEP_SUMMARY"
