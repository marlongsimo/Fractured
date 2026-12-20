using UnrealBuildTool;
public class TideTarget : TargetRules {
 public TideTarget(TargetInfo Target):base(Target) {
  Type=TargetType.Game;
  DefaultBuildSettings=BuildSettingsVersion.Latest;
  IncludeOrderVersion=EngineIncludeOrderVersion.Latest;
  ExtraModuleNames.Add("Tide");
 }
}
