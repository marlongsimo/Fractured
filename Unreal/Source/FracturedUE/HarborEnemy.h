#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "HarborEnemy.generated.h"

class AFracturedCharacter;
class UBakedMesh;
class UCapsuleComponent;

UCLASS()
class FRACTUREDUE_API AHarborEnemy : public AActor
{
    GENERATED_BODY()

public:
    AHarborEnemy();
    virtual void Tick(float DeltaSeconds) override;
    virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;
    bool ReceiveShot(AFracturedCharacter* Shooter, const FHitResult& Hit);

    UPROPERTY(Replicated) int32 Health = 200;
    UPROPERTY(Replicated) int32 Shield = 50;

protected:
    virtual void BeginPlay() override;

private:
    UPROPERTY() TObjectPtr<UBakedMesh> Body;
    UPROPERTY() TObjectPtr<UBakedMesh> Rifle;
    UPROPERTY() TObjectPtr<UBakedMesh> Magazine;
    UPROPERTY() TObjectPtr<UBakedMesh> Emitter;
    UPROPERTY() TArray<TObjectPtr<UCapsuleComponent>> Zones;
    UPROPERTY(Replicated) uint8 Action = 0;
    UPROPERTY(Replicated) double ActionTime = 0;
    UFUNCTION(NetMulticast, Unreliable) void MulticastSound(FName Cue);

    TArray<FVector> Poses;
    TArray<FVector2D> Curve;
    TWeakObjectPtr<AFracturedCharacter> Target;
    FVector Origin = FVector::ZeroVector;
    FRotator SpawnHeading = FRotator::ZeroRotator;
    float Multipliers[5] = {1,1,1,1,1};
    float RangeCm = 6000;
    float Interval = .1f;
    float ReloadSeconds = 2.1f;
    int32 Capacity = 24;
    int32 Rounds = 24;
    int32 Burst = 0;
    float PatrolSide = 1.f;
    float SlowLeft = 0;
    bool bShieldSlow = false;
    double NextShot = 0;
    double NextSearch = 0;

    double Clock() const;
    bool LoadData();
    int32 Damage(float DistanceCm, int32 Zone) const;
    void SwitchAction(uint8 Next, double Now, bool Restart = false);
    void UpdatePose(double Now);
    void Think(double Now, float Dt);
    void Strafe(float Dt);
    bool Sees(AFracturedCharacter* Player) const;
};
