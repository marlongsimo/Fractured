#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out="$PWD/Builds/macOS"
log="$out/Player-test.log"
: >"$log"
"$out/Fractured.app/Contents/MacOS/Fractured" -fracturedSmoke -logFile "$log" &
player=$!
# A missing startup scene or a script exception can prevent Application.Quit.
deadline=$((SECONDS+120))
while kill -0 "$player" 2>/dev/null; do
    if (( SECONDS >= deadline )); then
        kill -TERM "$player" 2>/dev/null || true
        sleep 2
        kill -KILL "$player" 2>/dev/null || true
        echo "Starttest nach 120 Sekunden abgebrochen. Siehe $log" >&2
        exit 1
    fi
    sleep 1
done
if ! wait "$player" || ! grep -Fq 'FRACTURED_SMOKE_OK 0.11.0' "$log" || grep -Eq 'Exception:|FRACTURED_SMOKE_FAILED' "$log"; then
    tail -n 60 "$log" >&2
    exit 1
fi
echo 'Starttest bestanden.'
