#!/bin/bash
# Rebuild the five armor tiles with a C++17 compiler and ImageMagick 6.
set -euo pipefail
cd "$(dirname "$0")"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
c++ -O3 -std=c++17 -Wall -Wextra -Werror -pedantic Coatings.cpp -o "$work/coatings"
seed=1
for rig in Vex VexFP; do
    prefix="../../HeroArt/Vex/Maps/T_${rig}_"
    for role in BaseColor MetalSmooth Normal Emission; do
        convert "$prefix$role.png" -depth 8 "rgba:$work/$role"
    done
    "$work/coatings" "$work/" "$seed"
    for role in BaseColor MetalSmooth Normal Emission; do
        type=png24
        if [ "$role" = MetalSmooth ]; then type=png32; fi
        convert -size 2048x2048 -depth 8 "rgba:$work/$role" -strip "$type:$prefix$role.png"
    done
    seed=2
done
c++ -O2 -std=c++17 TeamMask.cpp -o "$work/mask"
"$work/mask" | convert -size 2048x2048 -depth 8 gray:- -strip ../../SharedArt/Maps/T_Vex_TeamMask.png
