#include "TideNetwork.h"
#include "TideHelpers.h"
#include "Crew.h"
#include "CoreBreak.h"
#include "WeaponRules.h"
#include "TrainingRange.h"
#include "CollisionShape.h"
#include "Components/BoxComponent.h"
#include "Engine/World.h"
#include "Engine/OverlapResult.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "EngineUtils.h"
#include "GameFramework/Controller.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/Base64.h"
#include "Net/UnrealNetwork.h"
#include "Sound/SoundBase.h"
using namespace TideUtil;
void ATideArena::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const{
 Super::GetLifetimeReplicatedProps(OutLifetimeProps);
 DOREPLIFETIME(ATideArena,Changes);DOREPLIFETIME(ATideArena,InPlan);DOREPLIFETIME(ATideArena,RoundNumber);
 DOREPLIFETIME(ATideArena,BudgetA);DOREPLIFETIME(ATideArena,BudgetB);
}
void ATideArena::BeginPlay(){
 Super::BeginPlay();RebuildHarbor();
 if(HasAuthority())Publish();else SyncClient();
}
void ATideArena::Publish(){
 InPlan=Rules.planning;RoundNumber=Rules.round;BudgetA=Rules.credits[0];BudgetB=Rules.credits[1];
 Changes.SetNum(Dynamic.Num());
 for(int J=0;J<Dynamic.Num();J++){
  int I=Dynamic[J];auto& Out=Changes[J];const auto& R=Rules.states[I];
  Out.Key=I;Out.Damage=R.damage;Out.Votes=Rules.planning?Rules.score(I):0;
  Out.Position=FMath::RoundToInt(R.pos*10000);Out.Timer=FMath::CeilToInt((R.wait>0?R.wait:R.cool)*10);
  Out.Bits=int(R.broken)+2*R.echo+4*R.armor+8*R.target+16*R.running+32*R.blocked+64*(R.wait>0);
  if(Tide::layout[I].is("Panel"))Out.Grid=FBase64::Encode(R.tile.data(),256);
 }
}
void ATideArena::SyncClient(){
 if(HasAuthority()||Draw.Num()!=Tide::count)return;
 for(const auto& P:Changes){
  int I=P.Key;if(!Tide::valid(I))continue;
  auto& R=Rules.states[I];auto Old=R;
  R.broken=(P.Bits&1)!=0;R.echo=(P.Bits&2)!=0;R.armor=(P.Bits&4)!=0;
  R.target=(P.Bits&8)!=0;R.running=(P.Bits&16)!=0;R.blocked=(P.Bits&32)!=0;
  R.damage=P.Damage;R.pos=P.Position*.0001;R.wait=(P.Bits&64)?P.Timer*.1:0;R.cool=R.wait>0?0:P.Timer*.1;
  if(!P.Grid.IsEmpty()){TArray<uint8> Bytes;if(FBase64::Decode(P.Grid,Bytes)&&Bytes.Num()==256)FMemory::Memcpy(R.tile.data(),Bytes.GetData(),256);}
  if(R.damage!=Old.damage||R.broken!=Old.broken||R.armor!=Old.armor||R.tile!=Old.tile||R.pos!=Old.pos||R.blocked!=Old.blocked||(R.wait>0)!=(Old.wait>0))Refresh(I);
 }
}
int ATideArena::Votes(int I)const{for(const auto& Row:Changes)if(Row.Key==I)return Row.Votes;return 0;}
bool ATideArena::IsSite(FVector P,bool bSiteA)const{
 return FMath::Abs(P.Z)<210&&FVector::DistSquared2D(P,FVector(1400,bSiteA?-2400:2400,0))<=350.*350.;
}
void ATideArena::Signal_Implementation(int32 Sound,FVector Point){
 const auto* Session=ACoreBreak::Get(GetWorld());
 const float Volume=Session?Session->Volume:1.f;
 if(GetNetMode()!=NM_DedicatedServer&&Sound>0&&Sound<4)Debris(Sound,Point);
 if(GetNetMode()!=NM_DedicatedServer&&Audio.IsValidIndex(Sound)&&Audio[Sound]&&
 FVector::DistSquared(Point,UGameplayStatics::GetPlayerPawn(this,0)?UGameplayStatics::GetPlayerPawn(this,0)->GetActorLocation():Point)<FMath::Square(Sound==0?4200.:1800.))
  UGameplayStatics::PlaySoundAtLocation(this,Audio[Sound],Point,Volume*(Sound==0?.9f:.38f));
}
bool ATideArena::Blocked(int32 I,double From,double To)const{
 const auto& A=Tide::layout[I];
 FVector Delta=A.motor()?Travel(A):FVector::ZeroVector;
 FVector Half=(Ext(A)+Delta.GetAbs()*FMath::Abs(To-From))*.5+FVector(3,3,12);
 TArray<FOverlapResult> Hits;FCollisionQueryParams Params;Params.AddIgnoredActor(this);
 GetWorld()->OverlapMultiByObjectType(Hits,Center(A)+Delta*((From+To)*.5),FQuat::Identity,
  FCollisionObjectQueryParams(FCollisionObjectQueryParams::AllObjects),FCollisionShape::MakeBox(Half),Params);
 for(auto& H:Hits){auto* Other=H.GetActor();if(Other&&(Other->IsA<APawn>()||Other->ActorHasTag(TEXT("TideCore"))))return true;}
 return false;
}
void ATideArena::Tick(float Dt){
 Super::Tick(Dt);
 if(!GetWorld()->IsGameWorld()){
  if(Draw.IsEmpty()&&!IsTemplate())RebuildHarbor();
  return;
 }
 UpdateDebris(Dt);
 if(!HasAuthority()||InPlan)return;
 bool Dirty=false;
 for(int I:Dynamic){
  auto& R=Rules.states[I];if(!R.running&&R.cool<=0&&!R.broken)continue;
  if(!R.running&&!Tide::layout[I].transient()&&R.cool<=0)continue;
  auto Old=R;
  Rules.step(I,Dt,[this](int J,double F,double T){return Blocked(J,F,T);});
  if(Old.broken!=R.broken||Old.pos!=R.pos||Old.blocked!=R.blocked||(Old.wait>0)!=(R.wait>0)){Refresh(I);Dirty=true;}
  if(Old.wait>1&&R.wait<=1)Signal(0,Center(Tide::layout[I]));
  Dirty|=FMath::CeilToInt((R.cool+R.wait)*10)!=FMath::CeilToInt((Old.cool+Old.wait)*10);
 }
 if(Dirty)Publish();
}
int32 ATideArena::Aim(ACharacter* C,float Length)const{
 FHitResult H;FVector P=C->GetPawnViewLocation();FCollisionQueryParams Params;Params.AddIgnoredActor(C);
 if(GetWorld()->LineTraceSingleByChannel(H,P,P+C->GetBaseAimRotation().Vector()*Length,ECC_Visibility,Params))
  if(auto* I=Lookup.Find(H.GetComponent()))return *I;
 return -1;
}
void ATideArena::FireProfile(ACharacter* Shooter,int32 Profile){
 if(!HasAuthority()||!Shooter||InPlan||Profile<0||Profile>4)return;
 ACrewWalker* Fighter=Cast<ACrewWalker>(Shooter);
 auto AimRot=Fighter?Fighter->ShotRotation():Shooter->GetBaseAimRotation();
 TraceProfile(Shooter,Profile,AimRot.Vector());
 if(Profile==3){

  double Spread=Fighter&&Fighter->Scoped?.045:.073;
  for(int I=0;I<8;++I){
   double Angle=I*PI/4;
   FVector Offset(1,Spread*FMath::Cos(Angle),Spread*FMath::Sin(Angle));
   TraceProfile(Shooter,3,AimRot.RotateVector(Offset.GetSafeNormal()));
  }
 }
}
void ATideArena::TraceProfile(ACharacter* Shooter,int32 Profile,FVector Dir){
 if(!Shooter||!Crew::valid(Profile))return;
 FVector Start=Shooter->GetPawnViewLocation(),End=Start+Dir*(Crew::profiles[Profile].range*100.f);
 FCollisionQueryParams Params;Params.AddIgnoredActor(Shooter);
 float Power=1;
 for(int Layer=0;Layer<2;Layer++){
  FHitResult Hit;if(!GetWorld()->LineTraceSingleByChannel(Hit,Start,End,ECC_Visibility,Params))return;
  if(auto* Range=Cast<ATrainingRange>(Hit.GetActor())){
   Range->Strike(Cast<ACrewWalker>(Shooter),Profile,Power,Hit);return;
  }
  auto* Index=Lookup.Find(Hit.GetComponent());
  if(!Index){if(auto* C=Cast<ACrewWalker>(Shooter))C->Impact(Hit.GetActor(),Profile,Power,Hit.ImpactPoint);StructuralHit(TEXT("External"),Hit.ImpactPoint,Power);return;}
  int I=*Index;const auto& A=Tide::layout[I];
  StructuralHit(Str(A.id),Hit.ImpactPoint,Power);
  if(!A.health()){Signal(1,Hit.ImpactPoint);return;}
  FVector L=Hit.ImpactPoint-Center(A);
  int X=FMath::Clamp(FMath::FloorToInt(8+(A.turn?L.X:L.Y)/25),0,15);
  int Y=FMath::Clamp(FMath::FloorToInt(8+L.Z/25),0,15);
  if(!Rules.hit(I,FMath::RoundToInt((Profile==0?14:Profile==1?25:Profile==3?8:Profile==4?38:44)*Power),X,Y))return;
  Refresh(I);Publish();
  Signal(A.is("Glass")?2:A.is("Pipe")&&Rules.states[I].broken?3:1,Hit.ImpactPoint);
  if(Layer>0)return;
  if(A.is("Glass"))Power=.84f;else if(A.is("Crate"))Power=.54f;
  else if((Profile==2||Profile==4)&&(A.is("Panel")||A.is("Door")))Power=.33f;else return;
  // Exit the bounding box of the first layer, never skip a second obstacle.
  FVector Half=Ext(A)*.5;double Exit=1e6;
  for(int J=0;J<3;J++)if(FMath::Abs(Dir[J])>.00001)
   Exit=FMath::Min(Exit,((Dir[J]>0?Half[J]:-Half[J])-L[J])/Dir[J]);
  Start=Hit.ImpactPoint+Dir*(FMath::Max(0.,Exit)+.1);
  if(FVector::DotProduct(End-Start,Dir)<=0)return;
 }
}
void ATideArena::ResetWalker(ATideWalker* W){
 W->Using=false;W->Hold=0;W->GetCharacterMovement()->StopMovementImmediately();
 W->SetActorLocationAndRotation(SpawnAt(W->Slot),Facing(W->Slot),false,nullptr,ETeleportType::TeleportPhysics);
 if(W->GetController())W->GetController()->SetControlRotation(Facing(W->Slot));
}
void ATideArena::BeginPlanning(bool HalfTime){
 if(!HasAuthority()||InPlan)return;
 for(TActorIterator<ATideWalker> It(GetWorld());It;++It)ResetWalker(*It);
 if(!Rules.plan(HalfTime,[this](int I,double F,double T){return Blocked(I,F,T);}))return;
 for(TActorIterator<ACrewWalker> It(GetWorld());It;++It)It->Renew();
 for(TActorIterator<ACrewDevice> It(GetWorld());It;++It)It->Destroy();
 for(int I:Dynamic)Refresh(I);
 Publish();ForceNetUpdate();
}
void ATideArena::FinishPlanning(){
 if(!HasAuthority()||!InPlan)return;
 Rules.commit([this](int I,double F,double T){return Blocked(I,F,T);});
 for(int I:Dynamic)Refresh(I);
 Publish();ForceNetUpdate();
}
