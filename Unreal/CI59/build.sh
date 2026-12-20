#!/bin/bash
set -euo pipefail
[[ "$RUNNER_ENVIRONMENT" == github-hosted && "$UE_ROOT" == "$RUNNER_TEMP/UE59" ]]
tool="$UE_ROOT/Engine/Build/BatchFiles/Mac/Build.sh"
project="$PWD/Unreal/FracturedUE.uproject"
df -h .
case "$1" in
 tools)
    # BuildUBT publishes the DLL. Mac/Build.sh -buildubt only compiles it in 5.9.
    bash "$UE_ROOT/Engine/Build/BatchFiles/BuildUBT.sh"
    test -s "$UE_ROOT/Engine/Binaries/DotNET/UnrealBuildTool/UnrealBuildTool.dll"
    bash "$tool" ShaderCompileWorker Mac Development -architecture=arm64 -MaxParallelActions=2
    bash "$tool" UnrealPak Mac Development -architecture=arm64 -MaxParallelActions=2
    ;;
 editor)
    sed -i '' -e 's/BuildSettingsVersion.V5/BuildSettingsVersion.Latest/g' -e 's/EngineIncludeOrderVersion.Unreal5_5/EngineIncludeOrderVersion.Latest/g' Unreal/Source/*.Target.cs
    sed -i '' 's/"EngineAssociation": "5.5"/"EngineAssociation": "5.9"/' "$project"
    bash "$tool" FracturedUEEditor Mac Development "-Project=$project" -architecture=arm64 -MaxParallelActions=2
    ;;
 package)
    # Adapt the version gate and output names only inside the CI checkout.
    sed -i '' -e 's/(5, 5)/(5, 9)/g' -e 's/5\.5/5.9/g' -e 's/Fractured-UE-0/Fractured-UE59-0/g' -e 's/-ubtargs=-architecture=arm64/-ubtargs=-architecture=arm64 -MaxParallelActions=2/' Unreal/Mac/build.py
    bash Unreal/Mac/build.sh
    ;;
 *) exit 2 ;;
esac
