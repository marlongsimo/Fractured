#!/usr/bin/env bash
# Standalone Fractured checks. No Unity project or asset files are generated.
set -euo pipefail
cd "$(dirname "$0")/.."
export LC_ALL=C
for tool in mono mcs python3; do
    command -v "$tool" >/dev/null || { echo "Fehlendes Werkzeug: $tool" >&2; exit 1; }
done
out=$(mktemp -d "${TMPDIR:-/tmp}/fractured.XXXXXXXX")
trap 'rm -rf "$out"' EXIT
base=(Assets/LyraHeal.cs Assets/HarborBrain.cs Assets/HitSlow.cs Assets/CoreBreak.cs)
base+=(Assets/HeroCombat.cs Assets/HeroId.cs Assets/WeaponProfile.cs Assets/WeaponState.cs Assets/ReconRules.cs Assets/LyraGuard.cs)

run_check() {
    local name=$1
    shift
    echo "Prüfe $name"
    mcs -r:System.Numerics -out:"$out/$name.exe" "${base[@]}" "$@"
    mono "$out/$name.exe" >"$out/$name.txt" || { cat "$out/$name.txt" >&2; return 1; }
}

if [[ ${1:-} == --core-edges ]]; then
    run_check CoreEdges Source/CheckCoreEdges.cs
    cat "$out/CoreEdges.txt"
    exit 0
fi

for version in 8 9; do
    run_check "Trace$version" "Source/Check$version.cs"
    reference="Source/Trace$version.txt"
    if [[ "$version" == 9 ]]; then reference=Source/Trace9-current.txt; fi
    diff -u "$reference" "$out/Trace$version.txt"
done
run_check CoreEdges Source/CheckCoreEdges.cs
run_check Lyra Source/CheckLyra.cs
run_check Guard Source/CheckGuard.cs
run_check Recon Source/CheckRecon.cs
run_check Shield Source/CheckShield.cs
run_check CoreTimeline Assets/CoreTimeline.cs Source/CheckCoreTimeline.cs
python3 Source/CheckWeapons.py >"$out/Weapons.cs"
run_check Weapons Assets/ReloadMotion.cs Source/CheckWeapons.cs "$out/Weapons.cs"
python3 Source/CheckWeapons.py --hud >"$out/Hud.cs"
run_check Hud Assets/HudLayout.cs Source/Hud/CheckHud.cs "$out/Hud.cs"
python3 Source/CheckWeapons.py --heroes >"$out/Heroes.cs"
run_check Heroes Source/CheckHeroes.cs "$out/Heroes.cs"
echo "Alle elf Prüfgruppen bestanden."
