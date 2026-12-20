#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 -B Tools/CheckParts.py
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
for source in QA/*Test.cpp; do
    c++ -std=c++20 -Wall -Wextra -Werror -pedantic "$source" -o "$work/check"
    "$work/check"
done
bash -n ../Start.command
bash QA/LauncherTest.sh
bash -n ../DMG.command
python3 -B QA/CrewCheck.py
python3 -B QA/validate.py
python3 -B QA/parse.py
python3 -B QA/routes.py
python3 -B QA/MacTest.py >"$work/mac.log"
node QA/PlanTest.js
