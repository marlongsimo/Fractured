#!/usr/bin/env bash
# Exercise pipeline control flow on Linux. No Apple or Unity binaries required.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cp -R Mac ProjectSettings "$work/"
cd "$work"
mkdir bin
export PATH="$work/bin:$PATH" UNITY_EDITOR="$work/bin/TestUnity"
export DEVELOPER_ID_APPLICATION="Developer ID Application: Test" NOTARY_PROFILE="test"
cat >bin/mock <<'MOCK'
#!/usr/bin/env bash
set -eu
case "${0##*/}" in
  uname) if [[ $1 == -s ]]; then echo Darwin; else echo arm64; fi ;;
  security) echo "$DEVELOPER_ID_APPLICATION" ;;
  TestUnity)
    mkdir -p Builds/macOS/Fractured.app/Contents/MacOS
    touch Builds/macOS/Fractured.app/Contents/Info.plist
    cp bin/mock Builds/macOS/Fractured.app/Contents/MacOS/Fractured
    echo "Fractured 0.12.0 für Apple Silicon erstellt." > "${!#}" ;;
  Fractured) echo "${MARKER:-FRACTURED_SMOKE_OK 0.12.0}" > "${!#}" ;;
  lipo) echo "${ARCH:-arm64}" ;;
  plutil)
    case "$2" in
      CFBundleShortVersionString) echo 0.12.0 ;;
      CFBundleExecutable) echo Fractured ;;
      status) echo "${STATUS:-Accepted}" ;;
    esac ;;
  xcrun) echo "$*" >> calls ;;
  ditto) if [[ $1 != -c ]]; then cp -R "$1" "$2"; fi ;;
  hdiutil) if [[ $1 == create ]]; then touch "${!#}"; fi ;;
esac
MOCK
chmod +x bin/mock
for tool in uname security TestUnity lipo plutil xcrun ditto hdiutil xcode-select codesign spctl; do ln -s mock "bin/$tool"; done
bash Mac/build.sh
[[ ! -e calls ]]
(cd Builds/macOS && shasum -a 256 -c *.sha256)
bash Mac/build.sh --release
[[ $(grep -c 'notarytool submit' calls) == 2 ]]
if ARCH=x86_64 bash Mac/build.sh; then exit 1; fi
if MARKER=FAILED bash Mac/build.sh; then exit 1; fi
if STATUS=Invalid bash Mac/build.sh --release; then exit 1; fi
echo 'Mac pipeline simulations passed.'
