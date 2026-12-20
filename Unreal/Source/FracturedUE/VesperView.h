#pragma once

#include "CoreMinimal.h"
#include "Components/SceneComponent.h"
#include "VesperView.generated.h"

class UBakedMesh;
class UPointLightComponent;

UCLASS()
class FRACTUREDUE_API UVesperView : public USceneComponent
{
    GENERATED_BODY()

public:
    UVesperView();
    virtual void TickComponent(float DeltaTime, ELevelTick TickType,
        FActorComponentTickFunction* ThisTickFunction) override;

private:
    bool BuildView();
    UBakedMesh* LoadPart(const FString& Name, USceneComponent* Parent);
    FTransform Sample(const TArray<FTransform>& Track, float Frame) const;

    UPROPERTY() TArray<TObjectPtr<UBakedMesh>> Arms;
    UPROPERTY() TObjectPtr<UBakedMesh> Rifle;
    UPROPERTY() TObjectPtr<UBakedMesh> Bolt;
    UPROPERTY() TObjectPtr<UBakedMesh> Magazine;
    UPROPERTY() TObjectPtr<UBakedMesh> Flash;
    UPROPERTY() TObjectPtr<UPointLightComponent> Light;
    TArray<FTransform> GripTrack;
    TArray<FTransform> MagazineTrack;
    float Stride = 0.f;
    uint32 PreviousShot = 0;
    float FlashTime = 0.f;
    bool bReady = false;
    bool bLoweringSight = false;
};
