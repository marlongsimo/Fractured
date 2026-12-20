#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "MatchRules.h"
#include "CoreBreak.generated.h"

class ACrewWalker;
class UStaticMeshComponent;
class UPointLightComponent;
enum class ECorePhase : uint8 { Menu, Buy, Live, Planted, Result, End, Training };

UCLASS()
class TIDE_API ACoreBreak : public AActor {
 GENERATED_BODY()
public:
 ACoreBreak();
 static ACoreBreak* Get(UWorld* World);
 virtual void Tick(float Dt) override;
 virtual void CalcCamera(float DeltaTime,FMinimalViewInfo& OutResult) override;

 ECorePhase Phase=ECorePhase::Menu;
 bool Exploring=false;
 int32 TargetSite=0;
 bool Paused=false,Shop=false,IsTraining=false;
 int32 Difficulty=1,Quality=1;
 float Sensitivity=1,Volume=1;
 int32 Scores[2]={},Credits[10]={},Kills[10]={},Deaths[10]={},Round=1;
 float Left=0,Progress[10]={};
 FString Message;
 FVector CoreLocation=FVector::ZeroVector;
 int32 Carrier=-1,Spectating=-1;
 UPROPERTY(Transient) TObjectPtr<ACrewWalker> Players[10];

 void Start(bool Training,int Hero);
 void Explore(int Hero);
 void Buy(ACrewWalker* Unit,int Item);
 void Interact(ACrewWalker* Unit,bool Down);
 void SkipBuy();
 bool CanAct(ACrewWalker* Unit) const;
 void Killed(ACrewWalker* Victim,ACrewWalker* Killer);
 int AttackTeam() const{return TideMatch::side(Round);}
 static int Price(int Item){return TideMatch::price(Item);}
private:
 UPROPERTY() TObjectPtr<UStaticMeshComponent> Device;
 UPROPERTY() TObjectPtr<UPointLightComponent> Beacon;
 bool InSession=false;
 bool Held[10]={},Dead[10]={};
 float HideAfter[10]={};
 int32 Primary[10]={},PlantedSite=-1;
 double Remaining=0;
 TideMatch::Hold Channel;
 bool Registered(const ACrewWalker* Unit) const;
 int Zone(int Slot) const;
 void BeginRound(bool Training);
 void Finish(int Winner,const TCHAR* Reason);
 void StopUse();
 void DisplayCore();
 void UpdateView(bool Cycle=false);
 void SetTime(double Seconds);
};
