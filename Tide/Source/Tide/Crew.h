#pragma once
#include "Harbor.h"
#include "SurgeCycle.h"
#include "CrewRules.h"
#include "Crew.generated.h"

class UCameraComponent;
class UAnimSequence;
class USphereComponent;
class USoundBase;
class UPointLightComponent;
UCLASS()
class TIDE_API ACrewWalker : public ATideWalker {
 GENERATED_BODY()
public:
 ACrewWalker();
 virtual FVector GetPawnViewLocation()const override;
 virtual void Tick(float Dt) override;
 virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const override;
 UPROPERTY() TObjectPtr<UCameraComponent> Eyes;
 UPROPERTY() TObjectPtr<USkeletalMeshComponent> Arms;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> HandGun;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Magazine;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> BodyGun;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> BodyMag;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Pack;
 UPROPERTY(Transient) TMap<FString,TObjectPtr<UAnimSequence>> Sequences;
 UPROPERTY(Replicated) int32 Hero=0;
 UPROPERTY(Replicated) int32 Equipped=1;
 UPROPERTY(Replicated) int32 Ammo=32;
 UPROPERTY(Replicated) int32 HP=200;
 UPROPERTY(Replicated) int32 Armor=0;
 UPROPERTY(Replicated) int32 Bonus=0;
 UPROPERTY(Replicated) float ReadyQ=0;
 UPROPERTY(Replicated) float ReadyF=0;
 UPROPERTY(Replicated) bool Scoped=false;
 UFUNCTION(Server,Reliable) void Command(int32 Code);
 UFUNCTION(NetMulticast,Reliable) void Gesture(int32 Code,float Length);
 UFUNCTION(Client,Unreliable) void Ping(FVector At,bool Warning);
 void Renew();
 void Impact(AActor* Other,int Gun,float Scale,FVector Point);
 void TriggerGun(bool Down);
 FRotator ShotRotation() const;
 void Sound(const FString& Name,float Gain=1.f,bool Local=false);
 void ResetKick();
 bool Owns[5]={true,false,false,false,false};
 int ArmorCap=0,Reserve[5]={36,96,72,-1,-1};
 float HitUntil=0,HurtUntil=0,ShotTime=-10,Spread=1.5f,SlowEnd=0,Slow=0;
 float BreakUntil=0,SpottedUntil=0;
 FVector IncomingFrom=FVector::ZeroVector;
 bool LastHead=false,Burst=false;
 void AnimateBrass(float Dt,UStaticMeshComponent* GunMesh);
 struct FSpentCase {
  FVector Position=FVector::ZeroVector,Velocity=FVector::ZeroVector;
  FQuat Turn=FQuat::Identity;
  float Life=0;
  bool Bounced=false;
 };
 // 800 rounds per minute, at most 18 visible cases per shooter.
 FSpentCase Flights[18];
 UPROPERTY(Transient) TArray<TObjectPtr<UStaticMeshComponent>> Casings;
 int32 NextCase=0,PendingCase=-1;
 Crew::TriggerState FireControl;
 float AimAlpha=0,Climb=0,Drift=0,Bloom=0;
 int32 LastTeam=-1;
 UPROPERTY(Transient) TMap<FString,TObjectPtr<USoundBase>> Samples;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> HeldCore;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Flash;
 UPROPERTY() TObjectPtr<UPointLightComponent> Glow;
 FVector ThrowStart=FVector::ZeroVector;
 FQuat ThrowTurn=FQuat::Identity;
 bool Released=false;
 void Release(int Skill);
 void Act(float Dt);
 bool Spend(int Gun);
 void Animate(float Dt);
 void Play(bool First,const FString& Name,bool Loop,float Length);
 FString Status()const;
 float Clock()const;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Shell;
 TideSurge::Cycle Tube;
 void TubeChanged(TideSurge::Cycle::Stage Step,float Time);

 bool MagSound=false;
 int32 Stock[5]={12,32,24,5,12};
 int32 Loaded=-1,Shown=-1,Task=0,Pose=0;
 float Busy=0,Trigger=0,PoseLeft=0,Span=0,ShieldEnd=0,Regen=0,Momentum=0,Air=0,Landing=0;
 bool Pending=false,WasAir=false,LocalAim=false;
 FString CurrentFP,CurrentBody;
 FVector DashVector=FVector::ZeroVector;
 struct FPoint {FVector At;float End;bool Warning;};
 TArray<FPoint> Points;
};
UCLASS()
class TIDE_API ACrewDevice : public AActor {
 GENERATED_BODY()
public:
 ACrewDevice();
 virtual void Tick(float Dt) override;
 virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const override;
 UPROPERTY() TObjectPtr<USphereComponent> Shape;
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Visual;
 UPROPERTY(ReplicatedUsing=Display) int32 Kind=-1;
 UFUNCTION() void Display();
 TWeakObjectPtr<ACrewWalker> Target;
 int32 Team=-1;
 float Age=0,NextPulse=0;
 FVector Origin=FVector::ZeroVector,Goal=FVector::ZeroVector;
};
