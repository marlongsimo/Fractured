#!/bin/bash
set -euo pipefail
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
export UE_ROOT="$tmp/UE 5.9"
mkdir -p "$UE_ROOT/Engine/Build"
touch "$UE_ROOT/Engine/Build/Build.version" "$tmp/native python"
chmod +x "$tmp/native python"
sed -e 's@/usr/bin/arch@mock_arch@g' -e 's@/usr/bin/python3@"/missing"@g' -e 's@/opt/homebrew/bin/python3@"$PWD/native python"@g' ../Start.command > "$tmp/Start.command"
cd "$tmp"
mock_arch() {
    [[ $1 == -arm64 && $2 == "$PWD/native python" && $3 == -E ]] || return 1
    if [[ $4 == -c ]]; then return "${PROBE:-0}"; fi
    [[ $4 == -u && $5 == Tide/Tools/Mac.py && $6 == --dmg ]] || return 2
    echo "native start"
    return "${FAIL_BUILD:-0}"
}
export -f mock_arch
bash Start.command --dmg
grep -q 'native start' Builds/Build.log
if FAIL_BUILD=1 bash Start.command --dmg >/dev/null; then exit 1; fi
if PROBE=1 bash Start.command --dmg >/dev/null; then exit 1; fi
grep -q 'Kein natives Python' Builds/Build.log
