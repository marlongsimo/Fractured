using UnrealBuildTool;
public class Tide:ModuleRules {
 public Tide(ReadOnlyTargetRules Target):base(Target) {
  PCHUsage=PCHUsageMode.UseExplicitOrSharedPCHs;
  bUseUnity=false;
  PublicDependencyModuleNames.AddRange(new[]{"Core","CoreUObject","Engine","InputCore","NetCore","AIModule","GameplayTasks","NavigationSystem","PhysicsCore"});
 }
}
