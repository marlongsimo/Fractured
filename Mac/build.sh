#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
fail() { printf '%s\n' "$*" >&2; exit 1; }
case "$#:$*" in
    0:|1:--release) ;;
    *) fail "Aufruf: bash Mac/build.sh [--release]" ;;
esac
[[ $(uname -s) == Darwin && $(uname -m) == arm64 ]] || fail "Bitte ein natives Terminal auf einem Apple-Silicon-Mac verwenden."
xcode-select -p >/dev/null || fail "Apple-Entwicklertools installieren mit xcode-select --install"
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
editor=${UNITY_EDITOR:-"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"}
[[ -x $editor ]] || fail "Unity $version fehlt. Über Unity Hub installieren oder UNITY_EDITOR setzen."
if [[ $# == 1 ]]; then
    : "${DEVELOPER_ID_APPLICATION:?Developer ID Application fehlt}"
    : "${NOTARY_PROFILE:?Keychain-Profil fehlt}"
    security find-identity -v -p codesigning | grep -F -- "$DEVELOPER_ID_APPLICATION" >/dev/null || fail "Signatur mit privatem Schlüssel fehlt."
    xcrun notarytool history --keychain-profile "$NOTARY_PROFILE" >/dev/null
fi
out="$PWD/Builds/macOS"
mkdir -p "$out"
log="$out/Unity.log"
[[ ! -e Temp/UnityLockfile ]] || fail "Projekt in Unity schließen und erneut versuchen."
echo "Unity baut Fractured. Fortschritt in $log"
"$editor" -batchmode -quit -nographics -projectPath "$PWD" -buildTarget StandaloneOSX \
    -executeMethod MacBuild.Build -logFile "$log" || { tail -n 60 "$log" >&2; exit 1; }
grep -Fq 'Fractured 0.12.0 für Apple Silicon erstellt.' "$log" || fail "Kein erfolgreicher Unity-Build im Protokoll."
bash Mac/package.sh "$@"
