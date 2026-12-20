#pragma once
#include "CoreMinimal.h"
#include "AIController.h"
#include "CrewBot.generated.h"

class ACoreBreak;
class ACrewWalker;

UCLASS()
class TIDE_API ACrewBot : public AAIController {
 GENERATED_BODY()
public:
 ACrewBot();
 virtual void Tick(float Dt) override;
 // Aim is driven by sight, sound and the next waypoint, independently of walking.
 virtual void UpdateControlRotation(float DeltaTime,bool bUpdatePawn=true) override {}
private:
 void Purchase(ACrewWalker& W,ACoreBreak& Match);
 void Observe(ACrewWalker& W,ACoreBreak& Match,double Now);
 FVector Objective(ACrewWalker& W,ACoreBreak& Match,double Now);
 void Navigate(ACrewWalker& W,ACoreBreak& Match,FVector Goal,double Now);
 void Fight(ACrewWalker& W,ACoreBreak& Match,double Now,float Dt);
 TWeakObjectPtr<ACrewWalker> Enemy,Patient;
 TArray<FVector> Path;
 FVector LastContact=FVector::ZeroVector,LastGoal=FVector::ZeroVector,AimError=FVector::ZeroVector;
 double NextScan=0,NextPath=0,NextSkill=0,NextCover=0,HideUntil=0,ForgetAt=0;
 double ReactAt=0,NextError=0,NextBurst=0,BurstEnd=0,NextPress=0;
 bool Purchased=false,Flanked=false,Pressed=false;
 int32 Lane=0;
};
