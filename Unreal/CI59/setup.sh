#!/bin/bash
set -euo pipefail
[[ "$RUNNER_ENVIRONMENT" == github-hosted && "$RUNNER_OS" == macOS && "$UE_ROOT" == "$RUNNER_TEMP/UE59" ]]
[[ "$(uname -m)" == arm64 ]]
xcodebuild -version
xcrun --find metal
df -h .
# On this single-use hosted VM, retain the selected Xcode and remove redundant
# SDK installations. Never invoke this on a persistent or self-hosted Mac.
[[ "$DEVELOPER_DIR" == /Applications/Xcode_26.1.1.app/Contents/Developer ]]
sudo xcode-select --switch "$DEVELOPER_DIR"
(
for app in /Applications/Xcode_[0-9]*.app; do
    [[ -d "$app" && ! -L "$app" && ! "$app" -ef /Applications/Xcode_26.1.1.app ]] || continue
    echo "Freeing unused SDK on temporary hosted runner: $app"
    sudo rm -rf "$app"
done
) &
cleanup_pid=$!
git init -q "$UE_ROOT"
cd "$UE_ROOT"
git config core.ignorecase true
git fetch --depth=1 --no-tags https://github.com/UnrealEngine/UnrealEngine.git 3eff67728f3af055923319b71972e86b39cc77bd
git checkout -q --detach FETCH_HEAD
git log -1 --oneline
# Keep the working tree, discard only the disposable shallow Git object store.
rm -rf "$UE_ROOT/.git"
wait "$cleanup_pid"
df -h .
bash Setup.sh --force --no-cache --threads=8 --exclude=Win64 --exclude=Win32 --exclude=Linux --exclude=LinuxArm64 --exclude=Android --exclude=HoloLens --exclude=TVOS --exclude=VisionOS --exclude=MetaHuman > "$RUNNER_TEMP/setup.log" 2>&1 || {
    tr '\r' '\n' < "$RUNNER_TEMP/setup.log" | tail -25
    exit 1
}
tr '\r' '\n' < "$RUNNER_TEMP/setup.log" | tail -6
df -h .
