#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
mkdir -p Builds/UnrealMac
export UE_ROOT="${UE_ROOT:-/Users/Shared/Epic Games/UE_5.5}"
if [[ ! -f "$UE_ROOT/Engine/Build/Build.version" ]]; then
    echo "Unreal Engine 5.5 nicht gefunden unter $UE_ROOT."
    echo "Ziehe den installierten UE_5.5-Ordner aus dem Finder in dieses Fenster und drücke die Eingabetaste."
    read -r UE_ROOT
    UE_ROOT="${UE_ROOT% }"
    UE_ROOT="${UE_ROOT//\\ / }"
    export UE_ROOT
fi
echo "Fractured UE 0.1.0 · Lokaler Mac-Build"
if bash Unreal/Mac/build.sh 2>&1 | tee Builds/UnrealMac/Build.log; then
    open -R Builds/UnrealMac/Fractured-UE-0.1.0-arm64.dmg
else
    echo "Build fehlgeschlagen. Siehe Builds/UnrealMac/Build.log."
    exit 1
fi
