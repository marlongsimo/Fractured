#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p Builds
export UE_ROOT="${UE_ROOT:-/Users/Shared/Epic Games/UE_5.9}"
if [[ ! -f "$UE_ROOT/Engine/Build/Build.version" ]]; then
    echo "Ziehe den installierten UE_5.9-Ordner in dieses Fenster und drücke Enter."
    read -r UE_ROOT
    UE_ROOT="${UE_ROOT% }"
    UE_ROOT="${UE_ROOT//\\ / }"
    export UE_ROOT
fi
if ! python3 -u Tide/Tools/Mac.py "$@" 2>&1 | tee Builds/Build.log; then
    echo "Fractured konnte nicht starten. Details in Builds/Build.log"
    exit 1
fi
