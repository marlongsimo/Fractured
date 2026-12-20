#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
c++ -std=c++17 -Wall -Wextra -Werror -pedantic Unreal/Tests/CombatRules.cpp -o "$work/combat"
"$work/combat"
for script in Unreal/Mac/build.sh Unreal/Tools/prepare.sh Unreal/Mac/Start.command; do bash -n "$script"; done
python3 -B Unreal/Mac/test_build.py
python3 -B Unreal/Tests/verify.py
