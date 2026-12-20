using UnrealBuildTool;

public class FracturedUETarget : TargetRules
{
    public FracturedUETarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Game;
        DefaultBuildSettings = BuildSettingsVersion.V5;
        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_5;
        ExtraModuleNames.Add("FracturedUE");
    }
}
