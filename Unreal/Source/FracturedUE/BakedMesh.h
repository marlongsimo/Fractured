#pragma once
#include "CoreMinimal.h"
#include "ProceduralMeshComponent.h"
#include "BakedMesh.generated.h"

// A comparison-build mesh: one shared topology with sampled poses in centimetres.
UCLASS()
class FRACTUREDUE_API UBakedMesh : public UProceduralMeshComponent
{
    GENERATED_BODY()
public:
    UBakedMesh();
    bool LoadMesh(const FString& Name, bool bSolid=false);
    void Pose(float Frame);
    bool Ready() const { return FrameCount>0; }
private:
    int32 FrameCount=0;
    float LastFrame=-1.f;
    TArray<FVector3f> Samples;
    TArray<FVector> Points, Normals;
    TArray<int32> Indices;
    TArray<FColor> Colors;
    void Sample(float Frame);
};
