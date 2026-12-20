#!/usr/bin/env bash
# No network, Apple ID, Unity license or macOS SDK required.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cp -R Mac "$work/"
cd "$work"
export PATH="$work/bin:$PATH" OUTPUT_DIRECTORY="$work/Build Output"
mkdir -p bin "$OUTPUT_DIRECTORY" "Unity Player.app/Contents/MacOS" "Unity Player.app/Contents/Resources/Data"
touch "Unity Player.app/Contents/Info.plist" "Unity Player.app/Contents/Resources/Data/globalgamemanagers" "Unity Player.app/Contents/MacOS/Fractured"
chmod +x "Unity Player.app/Contents/MacOS/Fractured"
cat >bin/mock <<'MOCK'
#!/usr/bin/env bash
set -eu
case "${0##*/}" in
  uname) echo Darwin ;;
  ditto) if [[ $1 == -x ]]; then unzip -q "$3" -d "$4"; else cp -R "$1" "$2"; fi ;;
  lipo) echo "${ARCH:-arm64}" ;;
  plutil) if [[ $2 == CFBundleExecutable ]]; then echo Fractured; else echo "${VERSION:-0.11.0}"; fi ;;
  codesign) if [[ $1 == --force ]]; then exit 1; fi ;;
  xcrun) [[ ${STAPLED:-0} == 1 ]] ;;
  hdiutil)
    if [[ $1 == create ]]; then
        [[ -x "$5/Fractured.app/Contents/MacOS/Fractured" && -L "$5/Applications" ]]
        echo test >"${!#}"
    else [[ -f "$2" ]]; fi ;;
esac
MOCK
chmod +x bin/mock
for tool in uname ditto plutil lipo codesign hdiutil xcrun spctl; do ln -s mock "bin/$tool"; done
export UNITY_PLAYER_PATH="$PWD/Unity Player.app"
bash Mac/cloud.sh
(cd "$OUTPUT_DIRECTORY"; shasum -c *.sha256)
if ARCH=x86_64 bash Mac/cloud.sh; then exit 1; fi
if FRACTURED_NOTARIZED=1 bash Mac/cloud.sh; then exit 1; fi
export UNITY_PLAYER_PATH="$OUTPUT_DIRECTORY/Player.zip"
zip -qr "$UNITY_PLAYER_PATH" 'Unity Player.app'
if VERSION=0.9.9 bash Mac/cloud.sh; then exit 1; fi
FRACTURED_NOTARIZED=1 STAPLED=1 bash Mac/cloud.sh
unzip -q "$UNITY_PLAYER_PATH" -d result
(cd result; shasum -a 256 -c Fractured-0.11.0-arm64.dmg.sha256)
echo "Unity Cloud packaging simulations passed."
