using UnrealBuildTool;
public class FracturedUE : ModuleRules
{
    public FracturedUE(ReadOnlyTargetRules Target) : base(Target)
    {
        PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
        PublicDependencyModuleNames.AddRange(new[] {
            "Core", "CoreUObject", "Engine", "InputCore", "ProceduralMeshComponent", "PhysicsCore", "NetCore"
        });
    }
}
