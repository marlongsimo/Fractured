#!/bin/bash
# Unity Build Automation > Advanced settings > Post-build script.
set -euo pipefail
cd "$(dirname "$0")/.."
fail() { printf '%s\n' "$*" >&2; exit 1; }
[[ $(uname -s) == Darwin ]] || fail 'Für die DMG einen macOS-Builder auswählen.'
player=${UNITY_PLAYER_PATH:?Unity Build Automation muss UNITY_PLAYER_PATH setzen}
out=${OUTPUT_DIRECTORY:-$(dirname "$player")}
[[ -d "$out" ]] || fail "Ausgabeordner fehlt."
work=$(mktemp -d "${TMPDIR:-/tmp}/fractured.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
case "$player" in
    *.zip)
        ditto -x -k "$player" "$work/export"
        find "$work/export" -type d -name '*.app' -prune -print >"$work/apps"
        [[ $(wc -l <"$work/apps") -eq 1 ]] || fail 'Genau eine Unity-App im ZIP erwartet.'
        source_app=$(cat "$work/apps") ;;
    *.app) source_app="$player" ;;
    *) fail "Unbekanntes Unity-Format $player" ;;
esac
volume="$work/volume"
mkdir "$volume"
app="$volume/Fractured.app"
ditto "$source_app" "$app"
info="$app/Contents/Info.plist"
version=$(plutil -extract CFBundleShortVersionString raw -o - "$info")
[[ $version == 0.10.0 ]] || fail "Falsche Version $version. Pre-export-Methode MacBuild.ConfigureCloud prüfen."
exe=$(plutil -extract CFBundleExecutable raw -o - "$info")
[[ -n "$exe" && "$exe" != */* && -x "$app/Contents/MacOS/$exe" ]] || fail 'Ausführbarer Player fehlt.'
[[ $(lipo -archs "$app/Contents/MacOS/$exe") == arm64 ]] || fail 'Apple Silicon als Ziel wählen.'
[[ -e "$app/Contents/Frameworks/UnityPlayer.dylib" || -e "$app/Contents/Resources/Data/globalgamemanagers" ]] || fail 'Unity-Playerdaten fehlen.'
# Never overwrite the signature on a release build.
if [[ ${FRACTURED_NOTARIZED:-0} == 1 ]]; then
    xcrun stapler validate "$app"
    spctl --assess --type execute --verbose=2 "$app"
elif ! codesign --verify --deep --strict "$app" 2>/dev/null; then
    # Fresh unsigned Unity player on the test-only path.
    codesign --force --deep --sign - --timestamp=none "$app"
fi
codesign --verify --deep --strict --verbose=2 "$app"
ln -s /Applications "$volume/Applications"
name="Fractured-$version-arm64.dmg"
hdiutil create -volname Fractured -srcfolder "$volume" -format UDZO -fs HFS+ "$work/$name"
hdiutil verify "$work/$name"
(cd "$work"; shasum -a 256 "$name" >"$name.sha256"; shasum -a 256 -c "$name.sha256")
# Keep UBA's designated download path. Replace only the generated ZIP after verification.
if [[ "$player" == *.zip ]]; then
    (cd "$work"; zip -q -0 Download.zip "$name" "$name.sha256"; unzip -tq Download.zip)
    mv -f "$work/Download.zip" "$player"
fi
cp "$work/$name" "$work/$name.sha256" "$out/"
echo "DMG fertig. $out/$name"
