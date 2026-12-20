#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash Start.command --dmg
open -R Builds/Fractured-UE-0.13.0-arm64.dmg
