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
start_fractured() {
    local py
    for py in /usr/bin/python3 /opt/homebrew/bin/python3 "$(command -v python3 || true)"; do
        [[ -x "$py" ]] || continue
        if /usr/bin/arch -arm64 "$py" -E -c 'import platform,sys; sys.exit(0 if platform.machine()=="arm64" and sys.version_info >= (3,9) else 1)' 2>/dev/null; then
            echo "Fractured · Apple Silicon · $py (arm64)"
            /usr/bin/arch -arm64 "$py" -E -u Tide/Tools/Mac.py "$@"
            return $?
        fi
    done
    echo "Kein natives Python 3.9 oder neuer gestartet."
    echo "Prozess: $(/usr/bin/uname -m), Rosetta: $(/usr/sbin/sysctl -in sysctl.proc_translated 2>/dev/null || true)"
    if [[ "$(/usr/sbin/sysctl -in hw.optional.arm64 2>/dev/null)" == 0 ]]; then
        echo "Dieser Starter benötigt einen Mac mit Apple-Chip. Prüfe den Chip unter Über diesen Mac."
    else
        echo "Öffne Xcode, schließe die Einrichtung ab und prüfe /usr/bin/arch -arm64 /usr/bin/python3 --version"
    fi
    return 1
}
if ! start_fractured "$@" 2>&1 | tee Builds/Build.log; then
    echo "Fractured konnte nicht starten. Details in Builds/Build.log"
    exit 1
fi
