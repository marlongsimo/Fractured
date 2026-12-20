using UnrealBuildTool;

public class FracturedUEEditorTarget : TargetRules
{
    public FracturedUEEditorTarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Editor;
        DefaultBuildSettings = BuildSettingsVersion.V5;
        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_5;
        ExtraModuleNames.Add("FracturedUE");
    }
}
