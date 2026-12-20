#!/bin/bash
# Works with macOS Bash 3.2. The builder owns only Builds/UnrealMac.
set -euo pipefail
cd "$(dirname "$0")/../.."
exec python3 Unreal/Mac/build.py "$@"
