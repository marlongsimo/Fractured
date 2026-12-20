#!/bin/bash
# macOS / Bash 3.2. The default path is local and never submits a build to Apple.
set -euo pipefail
cd "$(dirname "$0")/.."

fail() { printf '%s\n' "$*" >&2; exit 1; }
release=0
case "$#:$*" in
    0:) ;;
    1:--release) release=1 ;;
    *) fail "Aufruf: bash Mac/package.sh [--release]" ;;
esac
[[ $(uname -s) == Darwin ]] || fail "Zum Verpacken ist macOS erforderlich."
version=0.12.0
out="$PWD/Builds/macOS"
app="$out/Fractured.app"
name="Fractured-$version-arm64.dmg"
entitlements="$PWD/Mac/Mono.plist"
info="$app/Contents/Info.plist"
[[ -f "$info" ]] || fail "Unity-Build fehlt unter $app"
actual=$(plutil -extract CFBundleShortVersionString raw -o - "$info")
[[ $actual == "$version" ]] || fail "Erwartet wurde Version $version, gefunden wurde $actual."
main=$(plutil -extract CFBundleExecutable raw -o - "$info")
[[ $main == Fractured ]] || fail "Unerwarteter Programmname im App-Bundle."
[[ $(lipo -archs "$app/Contents/MacOS/$main") == arm64 ]] || fail "Der Player muss ausschließlich ARM64 enthalten."
plutil -lint "$entitlements"

identity=-
sign=(--force --sign - --timestamp=none)
if ((release)); then
    : "${DEVELOPER_ID_APPLICATION:?Developer ID Application fehlt}"
    : "${NOTARY_PROFILE:?Keychain-Profil für notarytool fehlt}"
    identity=$DEVELOPER_ID_APPLICATION
    [[ $identity != - ]] || fail "Eine Ad-hoc-Signatur ist für die Veröffentlichung ungeeignet."
    xcrun --find notarytool >/dev/null
    xcrun --find stapler >/dev/null
    sign=(--force --sign "$identity" --timestamp --options runtime)
fi

work=$(mktemp -d "$out/.package.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
notarize() {
    local artifact=$1 submission="$work/submission.json" status
    xcrun notarytool submit "$artifact" --keychain-profile "$NOTARY_PROFILE" \
        --wait --output-format json >"$submission" || { cat "$submission" >&2; return 1; }
    cat "$submission"
    status=$(plutil -extract status raw -o - "$submission")
    [[ $status == Accepted ]] || fail "Apple hat die Einreichung nicht akzeptiert ($status)."
}
staple() {
    xcrun stapler staple "$1"
    xcrun stapler validate "$1"
}

# Sign leaf binaries before their enclosing code bundles. Never follow symlinks.
find "$app/Contents" -depth \( -type f -o -type d \) -print0 >"$work/paths"
while IFS= read -r -d '' path; do
    if [[ -f $path ]]; then
        description=$(file -b "$path")
        [[ $description == Mach-O* ]] || continue
        codesign "${sign[@]}" "$path"
    else
        case "$path" in
            *.framework|*.app|*.xpc|*.appex) codesign "${sign[@]}" "$path" ;;
            *.bundle|*.plugin)
                if [[ -d "$path/Contents/MacOS" ]]; then codesign "${sign[@]}" "$path"; fi ;;
        esac
    fi
done <"$work/paths"
codesign "${sign[@]}" --entitlements "$entitlements" "$app"
codesign --verify --deep --strict --verbose=2 "$app"
bash Mac/smoke.sh
if ((release)); then
    ditto -c -k --keepParent "$app" "$work/Fractured.zip"
    notarize "$work/Fractured.zip"
    staple "$app"
    spctl --assess --type execute --verbose=2 "$app"
fi

mkdir "$work/volume"
ditto "$app" "$work/volume/Fractured.app"
ln -s /Applications "$work/volume/Applications"
dmg="$work/$name"
hdiutil create -volname Fractured -srcfolder "$work/volume" -format UDZO -fs HFS+ "$dmg"
if ((release)); then
    codesign --force --sign "$identity" --timestamp "$dmg"
    codesign --verify --strict --verbose=2 "$dmg"
    notarize "$dmg"
    staple "$dmg"
    spctl --assess --type open --context context:primary-signature --verbose=2 "$dmg"
fi
hdiutil verify "$dmg"
(cd "$work"; shasum -a 256 "$name" >"$name.sha256")
mv -f "$dmg" "$out/$name"
mv -f "$dmg.sha256" "$out/$name.sha256"
printf 'Erstellt: %s\n' "$out/$name" "$out/$name.sha256"
