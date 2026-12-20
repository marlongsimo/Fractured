#include "CoreBreak.h"
#include "Crew.h"
#include "Camera/CameraTypes.h"
#include "Engine/World.h"
#include "InputCoreTypes.h"
#include "TideHelpers.h"
#include "Components/PointLightComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "EngineUtils.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/Controller.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "Sound/SoundBase.h"

ACoreBreak::ACoreBreak(){
 PrimaryActorTick.bCanEverTick=true;
 PrimaryActorTick.TickGroup=TG_PostUpdateWork; // Resolve all six input requests together.
 SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Anchor")));
 Device=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("CoreDevice"));
 Device->SetupAttachment(RootComponent);
 Device->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 Device->SetVisibility(false);
 Beacon=CreateDefaultSubobject<UPointLightComponent>(TEXT("Pulse"));
 Beacon->SetupAttachment(RootComponent);
 Beacon->SetRelativeLocation(FVector(0,0,45));
 Beacon->SetAttenuationRadius(210);
 Beacon->SetLightColor(FLinearColor(1.f,.22f,.035f));
 Beacon->SetCastShadows(false);
 Beacon->SetVisibility(false);
 Tags.Add(TEXT("TideCore"));
}
ACoreBreak* ACoreBreak::Get(UWorld* World){
 if(World)for(TActorIterator<ACoreBreak> It(World);It;++It)return *It;
 return nullptr;
}
bool ACoreBreak::Registered(const ACrewWalker* Unit) const{
 return IsValid(Unit)&&Unit->Slot>=0&&Unit->Slot<10&&Players[Unit->Slot].Get()==Unit;
}
bool ACoreBreak::CanAct(ACrewWalker* Unit) const{
 if(Paused||!Registered(Unit)||Unit->HP<=0||Dead[Unit->Slot]||Carrier==Unit->Slot)return false;
 if(Shop&&Unit->Slot==2)return false;
 return Phase==ECorePhase::Live||Phase==ECorePhase::Planted||(Phase==ECorePhase::Training&&Unit->Slot==2);
}
void ACoreBreak::SetTime(double Seconds){
 Remaining=FMath::Max(0.,Seconds);
 Left=static_cast<float>(Remaining);
}
void ACoreBreak::Start(bool Training,int Hero){
 Exploring=false;InSession=true;IsTraining=Training;Paused=false;Scores[0]=Scores[1]=0;Round=1;
 for(int I=0;I<10;++I){
  Credits[I]=1800;Kills[I]=Deaths[I]=0;
  if(ACrewWalker* W=Players[I]){
   W->Hero=I<5?(FMath::Clamp(Hero,0,2)+I+1)%3:(I-1)%5;
  }
 }
 BeginRound(Training);
}
void ACoreBreak::Explore(int Hero){
 Start(true,Hero);
 Exploring=true;
 SetTime(0);
}
void ACoreBreak::BeginRound(bool Training){
 TargetSite=(Round-1)%2;
 StopUse();
 Phase=Training?ECorePhase::Training:ECorePhase::Buy;
 Shop=!Training;
 SetTime(Training?60:15);
 Message.Reset();
 CoreLocation=FVector::ZeroVector;PlantedSite=-1;
 Device->SetVisibility(false);Beacon->SetVisibility(false);
 for(TActorIterator<ACrewDevice> It(GetWorld());It;++It)It->Destroy();
 for(int I=0;I<10;++I){
  ACrewWalker* W=Players[I];
  if(!W)continue;
  HideAfter[I]=0;
  Dead[I]=Training&&I!=2;
  W->SetActorHiddenInGame(Dead[I]);
  W->SetActorEnableCollision(!Dead[I]);
  W->GetCharacterMovement()->StopMovementImmediately();
  W->Points.Reset();
  if(Dead[I]){
   W->HP=0;W->Task=0;W->Pending=false;
   W->GetCharacterMovement()->DisableMovement();
   continue;
  }
  Primary[I]=0;
  for(int G=0;G<5;++G)W->Owns[G]=Training||G==0;
  W->Equipped=Training?2:0;W->ArmorCap=0;
  W->Renew();
  const int Spawn=AttackTeam()?(I+5)%10:I;
  const FRotator Rotation=TideUtil::Facing(Spawn);
  W->SetActorLocationAndRotation(TideUtil::SpawnAt(Spawn),Rotation,false,nullptr,ETeleportType::TeleportPhysics);
  if(W->GetController())W->GetController()->SetControlRotation(Rotation);
  if(!Training)W->GetCharacterMovement()->DisableMovement();
 }
 UpdateView();
 if(Players[2]&&Players[2]->Arena){
  ATideArena* A=Players[2]->Arena;
  A->Rules=Tide::Rules{};
  A->Rules.round=Round;
  for(int I:A->Dynamic)A->Refresh(I);
  A->Publish();
 }
}
void ACoreBreak::CalcCamera(float DeltaTime,FMinimalViewInfo& OutResult){
 Super::CalcCamera(DeltaTime,OutResult);
 // No surviving squadmate: look at the device from the unobstructed side.
 const FVector Focus=(PlantedSite>=0?CoreLocation:FVector(1400,TargetSite?2400:-2400,5))+FVector(0,0,24);
 FCollisionQueryParams Trace;
 Trace.AddIgnoredActor(this);
 for(ACrewWalker* W:Players)if(W)Trace.AddIgnoredActor(W);
 FVector Offset(0,0,70);
 for(double Angle:{35.,125.,215.,305.,0.}){
  const FVector Arm=Angle==0.?FVector(0,0,340):FVector(310,0,270).RotateAngleAxis(Angle,FVector::UpVector);
  FHitResult Hit;
  const bool Blocked=GetWorld()->LineTraceSingleByChannel(Hit,Focus,Focus+Arm,ECC_Visibility,Trace);
  const FVector Available=Blocked?Arm.GetSafeNormal()*FMath::Max(0.,static_cast<double>(Hit.Distance)-20.):Arm;
  if(Available.SizeSquared()>Offset.SizeSquared())Offset=Available;
  if(!Blocked)break;
 }
 OutResult.Location=Focus+Offset;
 OutResult.Rotation=(-Offset).Rotation();
 OutResult.FOV=75.f;
}
void ACoreBreak::UpdateView(bool Cycle){
 ACrewWalker* Local=Players[2];
 if(!Local)return;
 APlayerController* PC=Cast<APlayerController>(Local->GetController());
 if(!PC)return;
 // Keep possession on the local pawn. Only the camera follows the surviving ally.
 auto Alive=[this](int I){return Players[I]&&!Dead[I]&&Players[I]->HP>0;};
 int Slot=TideMatch::viewSlot(Alive(2),Alive(1),Alive(3));
 if(!Alive(2)&&Alive(1)&&Alive(3)&&Spectating>=0)
  Slot=Cycle?4-Spectating:Spectating;
 Spectating=Slot==2?-1:Slot;
 AActor* Target=Players[Slot].Get();
 if(!Alive(2)&&Spectating<0&&!IsTraining)Target=this;
 PC->SetViewTarget(Target);
 ensureMsgf(PC->GetPawn()==Local&&PC->GetViewTarget()==Target,
   TEXT("Core Break camera failed to switch to %s"),*GetNameSafe(Target));
}
void ACoreBreak::Buy(ACrewWalker* Unit,int Item){
 if(Phase!=ECorePhase::Buy||Paused||!Registered(Unit))return;
 const int I=Unit->Slot;
 if(Item>=7&&Item<=9){
  for(int J=I/5*5;J<I/5*5+5;++J){
   if(Players[J]&&Players[J]->Hero==Item-7){
    Swap(Unit->Hero,Players[J]->Hero);
    return;
   }
  }
  return;
 }
 if(!TideMatch::buy(Item,Credits[I],Primary[I],Unit->ArmorCap))return;
 for(int G=0;G<5;++G)Unit->Owns[G]=G==0||G==Primary[I];
 Unit->Weapon=Unit->Equipped=Primary[I];
 Unit->Ammo=Unit->Stock[Unit->Equipped];
 Unit->Armor=Unit->ArmorCap;
}
void ACoreBreak::SkipBuy(){
 if(Phase!=ECorePhase::Buy||Paused)return;
 Shop=false;Phase=ECorePhase::Live;SetTime(90);
 for(ACrewWalker* W:Players)if(W)W->GetCharacterMovement()->SetMovementMode(MOVE_Walking);
}
void ACoreBreak::Finish(int Winner,const TCHAR* Reason){
 StopUse();
 Shop=false;
 Device->SetVisibility(false);Beacon->SetVisibility(false);
 if(Phase==ECorePhase::Training){
  Phase=ECorePhase::End;Message=Reason;SetTime(0);
 }else{
  ++Scores[Winner];
  for(int I=0;I<10;++I)if(Players[I])Credits[I]=TideMatch::reward(Credits[I],I/5==Winner);
  Phase=Scores[Winner]>=7?ECorePhase::End:ECorePhase::Result;
  Message=FString(Winner==0?TEXT("Rundensieg  /  "):TEXT("Rundenverlust  /  "))+Reason;
  SetTime(Phase==ECorePhase::Result?4:0);
 }
 for(ACrewWalker* W:Players)if(W)W->GetCharacterMovement()->DisableMovement();
}
void ACoreBreak::Killed(ACrewWalker* Victim,ACrewWalker* Killer){
 if(!Registered(Victim)||Dead[Victim->Slot]||Paused)return;
 if(Phase!=ECorePhase::Live&&Phase!=ECorePhase::Planted&&Phase!=ECorePhase::Training)return;
 const int I=Victim->Slot;
 if(Carrier==I)StopUse();
 Victim->HP=0;Dead[I]=true;++Deaths[I];
 if(Registered(Killer)&&Killer->Slot/5!=I/5)++Kills[Killer->Slot];
 Victim->GetCharacterMovement()->DisableMovement();
 Victim->SetActorEnableCollision(false);
 if(I==2)Victim->SetActorHiddenInGame(true);
 else HideAfter[I]=1.2f;
 UpdateView();
 if(Phase==ECorePhase::Training){Finish(1,TEXT("Training verloren"));return;}
 int Alive[2]={};
 for(int J=0;J<10;++J)if(Players[J]&&!Dead[J]&&Players[J]->HP>0)++Alive[J/5];
 const int Winner=TideMatch::eliminated(AttackTeam(),Phase==ECorePhase::Planted,Alive[0],Alive[1]);
 if(Winner>=0)Finish(Winner,Winner==AttackTeam()?TEXT("Verteidigung ausgeschaltet"):TEXT("Angriff ausgeschaltet"));
}
void ACoreBreak::Interact(ACrewWalker* Unit,bool Down){
 if(!Registered(Unit))return;
 Held[Unit->Slot]=Down&&!Paused&&(Phase==ECorePhase::Live||Phase==ECorePhase::Planted);
}
int ACoreBreak::Zone(int Slot) const{
 if(Slot<0||!Held[Slot]||Dead[Slot]||(Shop&&Slot==2))return -1;
 ACrewWalker* W=Players[Slot];
 if(!W||W->HP<=0||!W->Arena||W->Task||!W->GetCharacterMovement()->IsMovingOnGround()||
    W->GetVelocity().SizeSquared2D()>25.)return -1;
 const bool Armed=Phase==ECorePhase::Planted;
 if((Slot/5==AttackTeam())==Armed)return -1;
 for(int Z=0;Z<2;++Z)if((!Armed||PlantedSite==Z)&&W->Arena->IsSite(W->GetActorLocation(),Z==0))return Z;
 return -1;
}
void ACoreBreak::StopUse(){
 if(Carrier>=0&&Players[Carrier]&&Players[Carrier]->HP>0)Players[Carrier]->Gesture(0,0);
 Carrier=-1;Channel.clear();
 for(int I=0;I<10;++I){Progress[I]=0;Held[I]=false;}
}
void ACoreBreak::DisplayCore(){
 if(!Device->GetStaticMesh()){
  UStaticMesh* Mesh=LoadObject<UStaticMesh>(nullptr,TEXT("/Game/Tide/Gear/SM_Core.SM_Core"),nullptr,LOAD_NoWarn);
  if(!Mesh)Mesh=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
  if(Mesh){
   Device->SetStaticMesh(Mesh);
   const FBox Bounds=Mesh->GetBoundingBox();
   const double Scale=44./FMath::Max(1.e-4,Bounds.GetSize().GetMax());
   Device->SetRelativeScale3D(FVector(Scale));
   Device->SetRelativeLocation(-Scale*FVector(Bounds.GetCenter().X,Bounds.GetCenter().Y,Bounds.Min.Z));
  }
 }
 SetActorLocation(CoreLocation);
 Device->SetVisibility(true);Beacon->SetVisibility(true);
}
void ACoreBreak::Tick(float Dt){
 Super::Tick(Dt);
 if(Paused)return;
 for(int I=0;I<10;++I){
  if(HideAfter[I]>0){
   HideAfter[I]-=Dt;
   if(HideAfter[I]<=0&&Dead[I]&&Players[I])Players[I]->SetActorHiddenInGame(true);
  }
 }
 if(Phase==ECorePhase::Menu){
  if(InSession){
   // Clear old purchases, timers, devices and the spectator camera on return.
   Start(false,Players[2]?Players[2]->Hero:0);
   Phase=ECorePhase::Menu;Shop=false;InSession=false;SetTime(0);
  }
  return;
 }
 if(Phase==ECorePhase::End||Exploring)return;
 if(Dead[2]&&Players[2]&&(Phase==ECorePhase::Live||Phase==ECorePhase::Planted)){
  auto* PC=Cast<APlayerController>(Players[2]->GetController());
  if(PC&&PC->WasInputKeyJustPressed(EKeys::Tab))UpdateView(true);
 }
 const double Before=Remaining;
 SetTime(Before-Dt);
 if(Phase==ECorePhase::Training){
  if(Kills[2]>=5)Finish(0,TEXT("Training bestanden"));
  else if(Remaining<=0)Finish(1,TEXT("Trainingszeit abgelaufen"));
  return;
 }
 if(Phase==ECorePhase::Result){
  if(Remaining<=0){++Round;BeginRound(false);}
  return;
 }
 if(Phase==ECorePhase::Buy){if(Remaining<=0)SkipBuy();return;}

 const bool Armed=Phase==ECorePhase::Planted;
 if(Armed)Beacon->SetIntensity(850.f+650.f*FMath::Cos(Left*(Left<=5?16.f:7.f)));
 // Human priority, then preserve an uninterrupted bot action.
 int Next=Zone(2)>=0?2:Zone(Carrier)>=0?Carrier:-1;
 if(Next<0)for(int I=0;I<10;++I)if(Zone(I)>=0){Next=I;break;}
 const int Site=Zone(Next);
 if(Carrier!=Next||Channel.site!=Site){
  StopUse();
  Carrier=Next;
  if(Carrier>=0)Players[Carrier]->Gesture(Armed?7:6,Armed?4.f:2.f);
 }
 for(bool& Request:Held)Request=false;
 const auto Event=Channel.advance(Next,Site,Armed,Dt,Before);
 if(Next>=0)Progress[Next]=static_cast<float>(Channel.elapsed/(Armed?4.:2.));
 if(Event==TideMatch::Event::Detonate){Finish(AttackTeam(),TEXT("Detonation"));return;}
 if(Event==TideMatch::Event::Timeout){Finish(1-AttackTeam(),TEXT("Zeit abgelaufen"));return;}
 if(Event==TideMatch::Event::NoneYet)return;
 const TCHAR* Cue=Armed?TEXT("/Game/Tide/Audio/ping.ping"):TEXT("/Game/Tide/Audio/warn.warn");
 if(auto* Sound=LoadObject<USoundBase>(nullptr,Cue,nullptr,LOAD_NoWarn))
  UGameplayStatics::PlaySound2D(this,Sound,Volume);
 if(Armed){Finish(1-AttackTeam(),TEXT("Core entschärft"));return;}
 CoreLocation=Players[Next]->GetActorLocation();
 CoreLocation.Z=5;
 PlantedSite=Site;Phase=ECorePhase::Planted;
 SetTime(30);StopUse();DisplayCore();
}
