#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "TrainingRange.generated.h"

class ACoreBreak;
class ACrewWalker;
class USphereComponent;
class UStaticMeshComponent;
class USoundBase;

struct FRelayFlight {
 TArray<FVector> Path;
 FVector Last=FVector::ZeroVector,Aim=FVector::ZeroVector;
 int32 Health=0;
 float Respawn=0,Fire=0,Memory=0,Replan=0,Hide=0,CoverReady=0,Slow=0,SlowEnd=0;
 bool Locked=false,SeekCover=false;
};

UCLASS()
class TIDE_API ATrainingRange : public AActor {
 GENERATED_BODY()
public:
 ATrainingRange();
 virtual void BeginPlay() override;
 virtual void Tick(float Dt) override;
 void Strike(ACrewWalker* Shooter,int Gun,float Scale,const FHitResult& Hit);
private:
 UPROPERTY() TObjectPtr<USphereComponent> Shape[3];
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Drone[3];
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Laser[3];
 UPROPERTY() TObjectPtr<USoundBase> Warning;
 UPROPERTY() TObjectPtr<USoundBase> Report;
 FRelayFlight Flight[3];
 bool Active=false;
 float Elapsed=0,PreviousLeft=0;
 void Hide(int I);
 void SpawnRelay(int I,bool Initial);
 void MoveRelay(int I,ACrewWalker* Player,bool Visible,float Dt);
 void UpdateRelay(int I,ACrewWalker* Player,ACoreBreak* Match,float Dt);
};
