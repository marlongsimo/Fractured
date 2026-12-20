#include "TidePlay.h"
#include "TideHelpers.h"
#include "Crew.h"
#include "CrewBot.h"
#include "CoreBreak.h"
#include "TrainingRange.h"
#include "Sound/SoundBase.h"
#include "Kismet/GameplayStatics.h"
#include "TimerManager.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "Components/SkeletalMeshComponent.h"
#include "Camera/CameraComponent.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Components/CapsuleComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerStart.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/GameStateBase.h"
#include "GameFramework/PlayerState.h"
#include "InputCoreTypes.h"
#include "Net/UnrealNetwork.h"
#include "UObject/ConstructorHelpers.h"
using namespace TideUtil;
ATideMode::ATideMode(){
 DefaultPawnClass=ACrewWalker::StaticClass();HUDClass=ATideHUD::StaticClass();
}
void ATideMode::InitGame(const FString& MapName,const FString& Options,FString& ErrorMessage){
 Super::InitGame(MapName,Options,ErrorMessage);
 TActorIterator<ATideArena> It(GetWorld());
 if(!It)GetWorld()->SpawnActor<ATideArena>();
 for(int I=0;I<10;I++){
  auto* P=GetWorld()->SpawnActor<APlayerStart>(SpawnAt(I),Facing(I));
  if(P)P->PlayerStartTag=FName(*FString::Printf(TEXT("%s%d"),I<5?TEXT("ATK"):TEXT("DEF"),I%5+1));
  Starts.Add(P);
 }
}
void ATideMode::PreLogin(const FString& Options,const FString& Address,const FUniqueNetIdRepl& UniqueId,FString& ErrorMessage){
 Super::PreLogin(Options,Address,UniqueId,ErrorMessage);
 if(Seats.Num()>=1)ErrorMessage=TEXT("Harbor full");
}
AActor* ATideMode::ChoosePlayerStart_Implementation(AController* Player){
 if(!Seats.Contains(Player)){
  for(int I:{2})if(!Seats.FindKey(I)){Seats.Add(Player,I);break;}
 }
 if(auto* S=Seats.Find(Player))if(Starts.IsValidIndex(*S)&&Starts[*S])return Starts[*S];
 return Super::ChoosePlayerStart_Implementation(Player);
}
void ATideMode::RestartPlayer(AController* NewPlayer){
 if(!NewPlayer)return;
 ChoosePlayerStart_Implementation(NewPlayer);if(!Seats.Contains(NewPlayer))return;
 Super::RestartPlayer(NewPlayer);
 if(auto* W=Cast<ATideWalker>(NewPlayer->GetPawn())){
  W->Slot=Seats.FindRef(NewPlayer);
  W->SetActorLocationAndRotation(SpawnAt(W->Slot),Facing(W->Slot),false,nullptr,ETeleportType::TeleportPhysics);
  NewPlayer->SetControlRotation(Facing(W->Slot));
 }
}
void ATideMode::Logout(AController* Exiting){
 if(auto* S=Seats.Find(Exiting))for(TActorIterator<ATideArena> It(GetWorld());It;++It){It->Rules.votes[*S]=-1;It->Publish();}
 Seats.Remove(Exiting);Super::Logout(Exiting);
}
ATideWalker::ATideWalker(){
 PrimaryActorTick.bCanEverTick=true;bReplicates=true;
 GetCapsuleComponent()->InitCapsuleSize(34,92);
 GetCapsuleComponent()->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
 BaseEyeHeight=74;CrouchedEyeHeight=43;bUseControllerRotationYaw=true;
 auto* Move=GetCharacterMovement();Move->MaxWalkSpeed=470;Move->MaxWalkSpeedCrouched=245;
 Move->JumpZVelocity=485;Move->GravityScale=1.5;Move->GetNavAgentPropertiesRef().bCanCrouch=true;Move->SetCrouchedHalfHeight(59);

}
void ATideWalker::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const{
 Super::GetLifetimeReplicatedProps(OutLifetimeProps);DOREPLIFETIME(ATideWalker,Slot);DOREPLIFETIME_CONDITION(ATideWalker,Hold,COND_OwnerOnly);
}
void ATideWalker::UseSwitch_Implementation(bool Down){if(auto* C=Cast<ACrewWalker>(this))if(C->HP<=0)return;Using=Down;Hold=0;Station=-1;}
void ATideWalker::CastVote_Implementation(int32 Key){
 if(Arena&&Arena->Rules.vote(Slot,Key))Arena->Publish();
}
void ATideWalker::Sprint_Implementation(bool On){LocalSprint=On;}
void ATideWalker::Duck_Implementation(bool On){if(On)Crouch();else UnCrouch();}
int32 ATideWalker::VoteTarget()const{
 if(!Arena)return -1;
 TArray<int> Options;
 for(int I:Arena->Dynamic)if(Arena->Rules.cost(I)&&(GetNetMode()==NM_Standalone||Tide::layout[I].side()==Slot/5))Options.Add(I);
 if(Options.IsEmpty())return -1;
 int N=Options.Num();return Options[(Selection%N+N)%N];
}
void ATideWalker::Tick(float Dt){
 Super::Tick(Dt);
 if(!IsValid(Arena)){for(TActorIterator<ATideArena> It(GetWorld());It;++It){Arena=*It;break;}}
 if(!Arena)return;
 if(HasAuthority()&&Using&&!Arena->InPlan){
  int I=Arena->Aim(this);
  if(I!=Station){Station=I;Hold=0;}
  if(Tide::valid(I)&&Tide::layout[I].is("Switch")){
   Hold+=Dt;
   if(Hold>=1&&Hold-Dt<1)for(TActorIterator<ACrewWalker> It(GetWorld());It;++It)
    if(It->Hero==2&&It->Slot/5!=Slot/5)It->Ping(Center(Tide::layout[I]),true);
   if(Hold>=2){
    int J=Tide::find(Tide::layout[I].zone);
    if(Arena->Rules.start(J)){Arena->Refresh(J);Arena->Publish();Arena->Signal(0,Center(Tide::layout[J]));}
    Hold=0;Using=false;
   }
  }
 }
 auto* Fighter=Cast<ACrewWalker>(this);
 auto* Core=ACoreBreak::Get(GetWorld());
 if(!Core||Slot<0||Slot>=10||Core->Paused||!Fighter||Core->Phase==ECorePhase::Menu)return;
 auto* PC=Cast<APlayerController>(GetController());
 if(Fighter->HP>0 && (Core->Phase==ECorePhase::Live||Core->Phase==ECorePhase::Planted||Core->Phase==ECorePhase::Training)){
  auto Sound=[Fighter](const FString& Key,float Gain){Fighter->Sound(Key,Gain);};
  bool Airborne=GetCharacterMovement()->IsFalling();
  if(WasFalling!=Airborne){Sound(Airborne?TEXT("jump"):TEXT("land"),.71f);StepDistance=0;}
  WasFalling=Airborne;
  if(!Airborne){
   StepDistance+=GetVelocity().Size2D()*Dt;
   if(StepDistance>(bIsCrouched?112.f:170.f)){
    FVector P=GetActorLocation();
    const TCHAR* Zone=FMath::Abs(P.Y)>2050?TEXT("tile"):FMath::Abs(P.X)<840?TEXT("metal"):P.X>1300?TEXT("power"):TEXT("lane");
    Sound(FString::Printf(TEXT("step_%s_%d"),Zone,1+(Foot++%2)),bIsCrouched?.10f:LocalSprint&&!Fighter->Scoped?.75f:.33f);
    StepDistance=0;
   }
  }
 }
 if(!PC||!IsLocallyControlled())return;
 auto Press=[PC](FKey Key){return PC->WasInputKeyJustPressed(Key);};
 auto Down=[PC](FKey Key){return PC->IsInputKeyDown(Key);};
 bool Playing=Core->Phase==ECorePhase::Live||Core->Phase==ECorePhase::Planted||Core->Phase==ECorePhase::Training;
 bool Held=Playing && !Core->Shop && Fighter->HP>0 && (Down(EKeys::E)||Down(EKeys::Gamepad_FaceButton_Right));
 const bool Moving=Down(EKeys::W)||Down(EKeys::A)||Down(EKeys::S)||Down(EKeys::D)||Down(EKeys::SpaceBar)||Down(EKeys::Gamepad_FaceButton_Bottom)
  ||FMath::Abs(PC->GetInputAnalogKeyState(EKeys::Gamepad_LeftX))>.15f||FMath::Abs(PC->GetInputAnalogKeyState(EKeys::Gamepad_LeftY))>.15f;
 Core->Interact(Fighter,Held&&!Moving);
 bool Switch=Held && Core->Progress[Slot]<=0 && Tide::valid(Arena->Aim(this));
 if(Switch!=SwitchHeld){UseSwitch(Switch);SwitchHeld=Switch;}
 if(Core->Shop||Fighter->HP<=0||(!Playing&&Core->Phase!=ECorePhase::Buy))return;
 auto Stick=[PC](FKey Key){
  float V=PC->GetInputAnalogKeyState(Key);
  return FMath::Abs(V)<.15f?0.f:V;
 };
 float X=0,Y=0;PC->GetInputMouseDelta(X,Y);
 const float Sens=Core->Sensitivity*(Fighter->Scoped?(Fighter->Equipped==4?.44f:.76f):1.f);
 auto Rot=PC->GetControlRotation();
 Rot.Yaw+=Sens*(X*.13f+Stick(EKeys::Gamepad_RightX)*Dt*190.f);
 Rot.Pitch=FMath::Clamp(FRotator::NormalizeAxis(Rot.Pitch)+Sens*(Y*.13f+Stick(EKeys::Gamepad_RightY)*Dt*135.f),-85.,85.);
 PC->SetControlRotation(Rot);
 if(!Core->CanAct(Fighter)){StopJumping();return;}
 FRotator Yaw(0,Rot.Yaw,0);
 AddMovementInput(Yaw.Vector(),int(Down(EKeys::W))-int(Down(EKeys::S))+Stick(EKeys::Gamepad_LeftY));
 AddMovementInput(FRotationMatrix(Yaw).GetUnitAxis(EAxis::Y),int(Down(EKeys::D))-int(Down(EKeys::A))+Stick(EKeys::Gamepad_LeftX));
 if(Press(EKeys::SpaceBar)||Press(EKeys::Gamepad_FaceButton_Bottom))Jump();
 if(!Down(EKeys::SpaceBar)&&!Down(EKeys::Gamepad_FaceButton_Bottom))StopJumping();
 bool Fast=Down(EKeys::LeftShift)||Down(EKeys::Gamepad_LeftThumbstick);
 bool Low=Down(EKeys::LeftControl)||Down(EKeys::C)||Down(EKeys::Gamepad_RightThumbstick);
 if(LocalSprint!=Fast){LocalSprint=Fast;Sprint(Fast);}
 if(LocalDuck!=Low){LocalDuck=Low;Duck(Low);}
}

void ATideMode::StartPlay(){
 Super::StartPlay();
 UWorld* World=GetWorld();
 auto* PC=World->GetFirstPlayerController();
 auto* Player=PC?Cast<ACrewWalker>(PC->GetPawn()):nullptr;
 TActorIterator<ATideArena> Map(World);
 if(!Map||!Player){UE_LOG(LogTemp,Error,TEXT("Fractured needs one local player and Neo Harbor"));return;}
 auto* Match=World->SpawnActor<ACoreBreak>();
 if(!Match)return;
 FActorSpawnParameters Always;
 Always.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
 for(int32 I:{1,2,3,6,7,8}){
  auto* W=I==2?Player:World->SpawnActor<ACrewWalker>(SpawnAt(I),Facing(I),Always);
  if(!W)continue;
  W->Slot=I;W->Hero=I%5-1;W->Arena=*Map;
  Match->Players[I]=W;
  if(I!=2){
   if(auto* AI=World->SpawnActor<ACrewBot>())AI->Possess(W);
  }
 }
 World->SpawnActor<ATrainingRange>();
 if(FParse::Param(FCommandLine::Get(),TEXT("FracturedSmoke"))){
  Match->Start(false,0);
  Match->SkipBuy();
  FTimerHandle Verify;
  GetWorldTimerManager().SetTimer(Verify,this,&ATideMode::CheckBuild,4.f,false);
 }
}
void ATideMode::CheckBuild(){
 auto* M=ACoreBreak::Get(GetWorld());
 auto* PC=GetWorld()->GetFirstPlayerController();
 bool Ready=M&&PC&&Cast<ATideHUD>(PC->GetHUD());
 if(M)for(int32 I:{1,2,3,6,7,8}){
  auto* W=M->Players[I].Get();
  Ready=Ready&&W&&W->GetController()&&W->Arena&&W->Arena->Draw.Num()==Tide::count
        &&W->GetActorLocation().Z>-50&&W->GetMesh()->GetSkeletalMeshAsset()
        &&(I!=2||(W->Arms->GetSkeletalMeshAsset()&&W->HandGun->GetStaticMesh()));
 }
 if(Ready){UE_LOG(LogTemp,Display,TEXT("FRACTURED_UE_SMOKE_OK"));}
 else{UE_LOG(LogTemp,Error,TEXT("FRACTURED_UE_SMOKE_FAILED"));}
 FPlatformMisc::RequestExit(false);
}
