#include "TrainingRange.h"
#include "BotRules.h"
#include "Crew.h"
#include "CoreBreak.h"
#include "WeaponRules.h"
#include "CollisionShape.h"
#include "Components/SphereComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/Controller.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Sound/SoundBase.h"

namespace {
FVector RelayHome(int I){
 // The two wings sit inside the 7 m wide gap between the spawn warehouses.
 return FVector(I==1?-2500:-2900,(I-1)*225,150);
}
}

ATrainingRange::ATrainingRange(){
 PrimaryActorTick.bCanEverTick=true;
 SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("RangeOrigin")));
 for(int I=0;I<3;++I){
  Shape[I]=CreateDefaultSubobject<USphereComponent>(*FString::Printf(TEXT("RelayTarget%d"),I));
  Shape[I]->SetupAttachment(GetRootComponent());
  Shape[I]->InitSphereRadius(38);
  Shape[I]->SetCollisionResponseToAllChannels(ECR_Ignore);
  Shape[I]->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
  Shape[I]->SetCollisionEnabled(ECollisionEnabled::NoCollision);
  Shape[I]->SetGenerateOverlapEvents(false);
  Drone[I]=CreateDefaultSubobject<UStaticMeshComponent>(*FString::Printf(TEXT("Relay%d"),I));
  Drone[I]->SetupAttachment(Shape[I]);
  Laser[I]=CreateDefaultSubobject<UStaticMeshComponent>(*FString::Printf(TEXT("WarningBeam%d"),I));
  Laser[I]->SetupAttachment(GetRootComponent());
  Laser[I]->SetCastShadow(false);
  for(auto* Mesh:{Drone[I].Get(),Laser[I].Get()}){
   Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
   Mesh->SetVisibility(false);
  }
 }
}
void ATrainingRange::BeginPlay(){
 Super::BeginPlay();
 auto* Asset=LoadObject<UStaticMesh>(nullptr,TEXT("/Game/Tide/Gear/SM_Relay.SM_Relay"));
 if(!Asset)Asset=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
 auto* Beam=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
 auto* Red=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Tide/Materials/M_RelayLaser.M_RelayLaser"),nullptr,LOAD_NoWarn);
 if(!Red){
  if(auto* Base=LoadObject<UMaterialInterface>(nullptr,TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"))){
   auto* Fallback=UMaterialInstanceDynamic::Create(Base,this);
   Fallback->SetVectorParameterValue(TEXT("Color"),FLinearColor(5,.01f,.01f));
   Red=Fallback;
  }
 }
 Warning=LoadObject<USoundBase>(nullptr,TEXT("/Game/Tide/Audio/warn.warn"));
 Report=LoadObject<USoundBase>(nullptr,TEXT("/Game/Tide/Audio/laser.laser"));
 for(int I=0;I<3;++I){
  if(Asset){
   Drone[I]->SetStaticMesh(Asset);
   const auto Bounds=Asset->GetBounds();
   const double Scale=37./FMath::Max(1.,Bounds.BoxExtent.GetMax());
   Drone[I]->SetRelativeScale3D(FVector(Scale));
   Drone[I]->SetRelativeLocation(-Bounds.Origin*Scale);
  }
  Laser[I]->SetStaticMesh(Beam);
  if(Red)Laser[I]->SetMaterial(0,Red);
 }
}
void ATrainingRange::Hide(int I){
 Shape[I]->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 Drone[I]->SetVisibility(false);
 Laser[I]->SetVisibility(false);
 Flight[I].Locked=false;
}
void ATrainingRange::SpawnRelay(int I,bool Initial){
 Flight[I]=FRelayFlight{};
 auto& R=Flight[I];
 R.Health=200;R.Last=RelayHome(I);
 R.Fire=Elapsed+(Initial?2.8f+((I+2)%3)*1.25f:2.2f);
 Shape[I]->SetWorldLocationAndRotation(R.Last,FRotator(0,180,0));
 Shape[I]->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
 Drone[I]->SetVisibility(true);
 Laser[I]->SetVisibility(false);
}
void ATrainingRange::Tick(float Dt){
 Super::Tick(Dt);
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||Match->Phase!=ECorePhase::Training||Match->Exploring||!Match->Players[2]){
  if(Active)for(int I=0;I<3;++I)Hide(I);
  Active=false;return;
 }
 if(Match->Paused)return;
 ACrewWalker* Player=Match->Players[2];
 if(!Active||Match->Left>PreviousLeft){
  Active=true;Elapsed=0;
  Player->SetActorLocationAndRotation(FVector(-3650,0,98),FRotator::ZeroRotator,false,nullptr,ETeleportType::TeleportPhysics);
  if(Player->GetController())Player->GetController()->SetControlRotation(FRotator::ZeroRotator);
  for(int I=0;I<3;++I)SpawnRelay(I,true);
 }
 PreviousLeft=Match->Left;
 Elapsed+=Dt;
 for(int I=0;I<3&&Player->HP>0&&Match->Kills[2]<5;++I){
  if(Flight[I].Health<=0){
   if(Elapsed<Flight[I].Respawn)continue;
   SpawnRelay(I,false);
  }
  UpdateRelay(I,Player,Match,Dt);
 }
}

void ATrainingRange::MoveRelay(int I,ACrewWalker* Player,bool Visible,float Dt){
 auto& R=Flight[I];
 FVector Here=Shape[I]->GetComponentLocation();
 const bool Alert=Elapsed<R.Memory;
 FCollisionQueryParams Params;Params.AddIgnoredActor(this);
 if(Player->Arena&&(R.SeekCover||(Elapsed>=R.Hide&&Elapsed>=R.Replan))){
  const auto Start=TideBot::Point{Here.X,Here.Y};
  TideBot::Grid Grid(Player->Arena->Rules);
  for(int J=0;J<3;++J)if(J!=I&&Flight[J].Health>0){
   const FVector Peer=Shape[J]->GetComponentLocation();
   Grid.avoid({Peer.X,Peer.Y});
  }
  std::vector<TideBot::Point> Route;
  if(R.SeekCover){
   R.SeekCover=false;
   FCollisionQueryParams Sight=Params;Sight.AddIgnoredActor(Player);
   const FVector Eye=Player->GetPawnViewLocation();
   Route=Grid.cover(Start,{Eye.X,Eye.Y},[&](TideBot::Point P){
    return GetWorld()->LineTraceTestByChannel(Eye,FVector(P.x,P.y,150),ECC_Visibility,Sight);
   });
   if(!Route.empty()){R.Hide=Elapsed+3.6f;R.CoverReady=Elapsed+6;}
  }
  if(Route.empty()){
   FVector Goal=Alert?R.Last:RelayHome(I);
   if(Visible){
    const FVector Away=(Here-Goal).GetSafeNormal2D();
    // Two flanking positions and a centre drone at rifle distance.
    Goal+=Away*(I==1?450.:310.);
    if(I!=1)Goal+=FVector(-Away.Y,Away.X,0)*((I-1)*265.);
   }
   if(FVector::Dist2D(Goal,Here)>55)Route=Grid.route(Start,{Goal.X,Goal.Y});
  }
  R.Path.Reset();
  for(auto P:Route)R.Path.Add(FVector(P.x,P.y,150));
  R.Replan=Elapsed+.4f;
 }
 float Remaining=Dt*(Elapsed<R.Hide?460.f:I==1?320.f:420.f)*(Elapsed<R.SlowEnd?1-R.Slow:1);
 while(Remaining>0&&!R.Path.IsEmpty()){
  const FVector Delta=R.Path[0]-Here;
  const double Travel=FMath::Min(double(Remaining),Delta.Size2D());
  Here+=Delta.GetSafeNormal2D()*Travel;
  Remaining-=float(Travel);
  if(Delta.Size2D()>Travel)break;
  R.Path.RemoveAt(0,1,EAllowShrinking::No);
 }
 Here.Z=150+18*FMath::Sin(Elapsed*2.7f+I*2);
 FHitResult Block;
 if(GetWorld()->SweepSingleByChannel(Block,Shape[I]->GetComponentLocation(),Here,FQuat::Identity,
      ECC_Visibility,FCollisionShape::MakeSphere(38),Params)){
  Here=Block.Location;R.Path.Reset();
 }
 Shape[I]->SetWorldLocation(Here);
 Shape[I]->SetWorldRotation(FRotator(0,Alert?(R.Last-Here).Rotation().Yaw:180,0));
}

void ATrainingRange::UpdateRelay(int I,ACrewWalker* Player,ACoreBreak* Match,float Dt){
 auto& R=Flight[I];
 FCollisionQueryParams Params;Params.AddIgnoredActor(this);
 const FVector Point=Player->GetActorLocation()+FVector(0,0,20);
 auto Visible=[&](){
  FHitResult Hit;
  return GetWorld()->LineTraceSingleByChannel(Hit,Shape[I]->GetComponentLocation(),Point,
    ECC_Visibility,Params)&&Hit.GetActor()==Player;
 };
 if(!R.Locked){
  const double Distance=FVector::Distance(Shape[I]->GetComponentLocation(),Point);
  const double Speed=Player->GetVelocity().Size2D();
  const double Noise=GetWorld()->GetTimeSeconds()-Player->ShotTime<.2?3000:
   Player->GetCharacterMovement()->IsFalling()?1900:Player->Hero==0&&Player->Task==1?1700:
   Speed>510?1600:Speed>260?600:Player->Task==3?500:Speed>35?200:0;
  bool Clear=Distance<=FMath::Max(2200.,Noise)&&Visible();
  if(Distance<Noise*(Clear?1.:.58)){R.Last=Point;R.Memory=Elapsed+4;}
  const bool Seen=Clear&&Distance<=(Elapsed<R.Memory?2200:700);
  if(Seen){R.Last=Point;R.Memory=Elapsed+4;}
  MoveRelay(I,Player,Seen,Dt);
  if(!Seen||Elapsed<R.Hide||Elapsed<R.Fire-.8f||!Visible())return;
  R.Locked=true;R.Aim=Point;R.Fire=Elapsed+.8f;
  if(Warning)UGameplayStatics::PlaySoundAtLocation(this,Warning,Shape[I]->GetComponentLocation(),.35f*Match->Volume);
 }
 // Keep both ends fixed during wind-up. The live trace can still hit cover
 // or miss a player who has sidestepped since the warning began.
 const FVector Start=Shape[I]->GetComponentLocation(),Delta=R.Aim-Start;
 const FVector Direction=Delta.GetSafeNormal();
 FHitResult Hit;
 bool Found=GetWorld()->LineTraceSingleByChannel(Hit,Start,Start+Direction*6000,ECC_Visibility,Params);
 if(Elapsed<R.Fire){
  const double Length=Found?FMath::Min(double(Hit.Distance),Delta.Size()):Delta.Size();
  Laser[I]->SetWorldLocationAndRotation(Start+Direction*(Length*.5),FRotationMatrix::MakeFromZ(Direction).Rotator());
  Laser[I]->SetWorldScale3D(FVector(.023,.023,Length*.01));
  Laser[I]->SetVisibility(Length>1);
  return;
 }
 Laser[I]->SetVisibility(false);R.Locked=false;R.Fire=Elapsed+3.75f;
 if(Report)UGameplayStatics::PlaySoundAtLocation(this,Report,Start,.65f*Match->Volume);
 if(!Found||Hit.GetActor()!=Player)return;
 const float Now=GetWorld()->GetTimeSeconds();
 const int Source=I==0?1:I==1?2:4;
 Player->Slow=Crew::slow(Source,Player->Bonus+Player->Armor>0);
 Player->SlowEnd=Now+Crew::profiles[Source].slowSeconds;
 Player->IncomingFrom=Start;Player->HurtUntil=Now+.28f;
 Player->Regen=Player->Clock()+(Player->Hero==1?2:4);
 Crew::hurt(25,Player->HP,Player->Armor,Player->Bonus);
 if(!Player->HP)Match->Killed(Player,nullptr);
 else if(!Player->Task)Player->Gesture(10,.25f);
}

void ATrainingRange::Strike(ACrewWalker* Shooter,int Gun,float Scale,const FHitResult& Hit){
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Active||!Shooter||!Match||Match->Exploring||Match->Phase!=ECorePhase::Training||
    Match->Kills[2]>=5||!Match->CanAct(Shooter))return;
 for(int I=0;I<3;++I){
  auto& R=Flight[I];
  if(Hit.GetComponent()!=Shape[I].Get()||R.Health<=0)continue;
  const bool Sensor=Hit.ImpactPoint.Z>Shape[I]->GetComponentLocation().Z+12;
  const int Damage=Crew::hit(Gun,float(FVector::Dist(Shooter->GetPawnViewLocation(),Hit.ImpactPoint))*.01f,
    Sensor?Crew::Zone::Head:Crew::Zone::Body,Scale);
  if(Damage<=0)return;
  R.Health-=Damage;
  Shooter->HitUntil=GetWorld()->GetTimeSeconds()+.16f;Shooter->LastHead=Sensor;
  Shooter->Sound(Sensor?TEXT("crit"):TEXT("ping"),.6f,true);
  if(R.Health<=0){
   ++Match->Kills[2];R.Respawn=Elapsed+1.5f;Hide(I);
  }else{
   R.Last=Shooter->GetActorLocation();R.Memory=Elapsed+5;
   R.Slow=Crew::slow(Gun,false);R.SlowEnd=Elapsed+Crew::profiles[Gun].slowSeconds;
   if(Elapsed>=R.CoverReady){
    R.SeekCover=true;R.Locked=false;Laser[I]->SetVisibility(false);
   }
  }
  return;
 }
}
