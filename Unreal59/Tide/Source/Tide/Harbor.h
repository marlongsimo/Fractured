#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "TideCore.h"
#include "InputCoreTypes.h"
#include "Harbor.generated.h"

class UBoxComponent;
class UInstancedStaticMeshComponent;
class UStaticMeshComponent;
class ATideWalker;

USTRUCT()
struct FTideNet {
 GENERATED_BODY()
 UPROPERTY() int32 Key=0;
 UPROPERTY() int32 Bits=0;
 UPROPERTY() int32 Damage=0;
 UPROPERTY() int32 Position=0;
 UPROPERTY() int32 Timer=0;
 UPROPERTY() int32 Votes=0;
 UPROPERTY() FString Grid;
};
struct FTideShard {
 UStaticMeshComponent* Mesh=nullptr;
 FVector Point=FVector::ZeroVector,Velocity=FVector::ZeroVector;
 float Life=0;
 bool Vapor=false;
};
struct FTideDraw {
 UBoxComponent* Box=nullptr;
 UStaticMeshComponent* Skin=nullptr;
 TArray<UStaticMeshComponent*> Rects;
 FVector Home=FVector::ZeroVector;
};
UCLASS()
class TIDE_API ATideArena:public AActor {
 GENERATED_BODY()
public:
 ATideArena();
 virtual void BeginPlay() override;
 virtual void Tick(float Dt) override;
#if WITH_EDITOR
 virtual bool ShouldTickIfViewportsOnly()const override{return true;}
#endif
 virtual void OnConstruction(const FTransform& Transform) override;
 virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;
 UFUNCTION(CallInEditor,BlueprintCallable,Category="Tide") void RebuildHarbor();
 UFUNCTION(BlueprintPure,Category="Tide") bool IsSite(FVector Location,bool bSiteA)const;
 UFUNCTION(BlueprintCallable,BlueprintAuthorityOnly,Category="Tide") void BeginPlanning(bool HalfTime);
 UFUNCTION(BlueprintCallable,BlueprintAuthorityOnly,Category="Tide") void FinishPlanning();
 UFUNCTION(BlueprintCallable,BlueprintAuthorityOnly,Category="Tide") void FireProfile(ACharacter* Shooter,int32 Profile);
 void TraceProfile(ACharacter* Shooter,int32 Profile,FVector Dir);
 UFUNCTION(BlueprintImplementableEvent,Category="Tide") void StructuralHit(const FString& PartID,FVector ImpactPoint,float Residual);
 UFUNCTION(NetMulticast,Unreliable) void Signal(int32 Sound,FVector Point);
 UFUNCTION() void SyncClient();
 UPROPERTY(ReplicatedUsing=SyncClient) TArray<FTideNet> Changes;
 UPROPERTY(Replicated) bool InPlan=false;
 UPROPERTY(Replicated) int32 RoundNumber=1;
 UPROPERTY(Replicated) int32 BudgetA=100;
 UPROPERTY(Replicated) int32 BudgetB=100;
 Tide::Rules Rules;
 TArray<int32> Dynamic;
 TMap<const UPrimitiveComponent*,int32> Lookup;
 TArray<FTideDraw> Draw;
 TArray<FTideShard> Shards;
 int32 Cursor=0;
 void Debris(int32 Sound,FVector Point);
 void UpdateDebris(float Dt);
 TMap<FString,UInstancedStaticMeshComponent*> Batches;
 UPROPERTY(Transient) TMap<FString,TObjectPtr<UMaterialInterface>> Palette;
 UPROPERTY(Transient) TMap<FString,TObjectPtr<UStaticMesh>> Library;
 UPROPERTY(Transient) TArray<TObjectPtr<class USoundBase>> Audio;
 int32 Aim(ACharacter* C,float Length=330.f)const;
 bool Blocked(int32 I,double From,double To)const;
 void Refresh(int32 I);
 void Publish();
 int Votes(int I)const;
 void ResetWalker(ATideWalker* W);
 UMaterialInterface* Paint(const FString& Key);
 UStaticMesh* Asset(const FString& Key);
};
UCLASS()
class TIDE_API ATideWalker:public ACharacter {
 GENERATED_BODY()
public:
 ATideWalker();
 virtual void Tick(float Dt) override;
 virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;
 UPROPERTY(Replicated) int32 Slot=-1;
 UPROPERTY(Replicated) float Hold=0;
 UPROPERTY() TObjectPtr<ATideArena> Arena;
 float StepDistance=0;
 bool WasFalling=false,SwitchHeld=false;
 int32 Foot=0;
 UFUNCTION(Server,Reliable) void UseSwitch(bool Down);
 UFUNCTION(Server,Reliable) void CastVote(int32 Key);
 UFUNCTION(Server,Reliable) void Sprint(bool On);
 UFUNCTION(Server,Reliable) void Duck(bool On);
 int32 Weapon=1,Selection=0,Station=-1;
 double NextShot=0,ClientNext=0;
 bool Using=false,LocalSprint=false,LocalDuck=false;
 int32 VoteTarget()const;
};
UCLASS()
class TIDE_API ATideMode:public AGameModeBase {
 GENERATED_BODY()
public:
 ATideMode();
 virtual void StartPlay() override;
 void CheckBuild();
 virtual void InitGame(const FString& MapName,const FString& Options,FString& ErrorMessage) override;
 virtual AActor* ChoosePlayerStart_Implementation(AController* Player) override;
 virtual void RestartPlayer(AController* NewPlayer) override;
 virtual void Logout(AController* Exiting) override;
 virtual void PreLogin(const FString& Options,const FString& Address,const FUniqueNetIdRepl& UniqueId,FString& ErrorMessage) override;
 TMap<AController*,int32> Seats;
 TArray<AActor*> Starts;
};
UCLASS()
class TIDE_API ATideHUD:public AHUD {
 GENERATED_BODY()
public:
 virtual void DrawHUD() override;
 bool ShowHeroes(float Scale);
 UPROPERTY(Transient) TObjectPtr<class ACameraActor> PreviewCamera;
 UPROPERTY(Transient) TObjectPtr<class USkeletalMeshComponent> PreviewBody;
 UPROPERTY(Transient) TObjectPtr<class UAnimSequence> PreviewClip;
 int32 PreviewHero=0,PreviewIndex=0;
 bool PreviewOrange=false;
 double PreviewStart=0,LastDisplay=0;
 float PreviewYaw=0;
 int32 FrontHero=0, FocusIndex=0, LastPage=-1;
 bool OptionsOpen=false, CursorActive=false, LargeReticle=false;
 TSet<FKey> HeldKeys;
 UPROPERTY(Transient) TMap<FString,TObjectPtr<class UTexture2D>> HudArt;
};
