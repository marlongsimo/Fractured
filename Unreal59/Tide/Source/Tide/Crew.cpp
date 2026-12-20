#include "Crew.h"
#include "CrewRules.h"
#include "CoreBreak.h"
#include "Kismet/GameplayStatics.h"
#include "Sound/SoundBase.h"
#include "Components/PointLightComponent.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/Paths.h"
#include "ReferenceSkeleton.h"
#include "Camera/CameraComponent.h"
#include "Camera/PlayerCameraManager.h"
#include "Components/CapsuleComponent.h"
#include "Components/SphereComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/StaticMesh.h"
#include "Animation/AnimSequence.h"
#include "EngineUtils.h"
#include "Engine/World.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/GameStateBase.h"
#include "GameFramework/PlayerController.h"
#include "InputCoreTypes.h"
#include "Net/UnrealNetwork.h"

namespace {
const TCHAR* Names[]={TEXT("Vex"),TEXT("Lyra"),TEXT("Pulse")};
const TCHAR* Guns[]={TEXT("Spark"),TEXT("Rift"),TEXT("Vesper72"),TEXT("Surge"),TEXT("Orion")};
const TCHAR* Actions[][2]={{TEXT("Dash"),TEXT("SelfHeal")},{TEXT("Heal_Send"),TEXT("Guard_Pulse")},{TEXT("Sensor_Place"),TEXT("Probe_Fire")}};
template<class T> T* CrewLoad(const FString& Path){
 return LoadObject<T>(nullptr,*(FString(TEXT("/Game/Tide/Crew/"))+Path+TEXT(".")+FPaths::GetCleanFilename(Path)));
}
UStaticMesh* Gear(const FString& Name){return CrewLoad<UStaticMesh>(FString(TEXT("Gear/SM_"))+Name);}
bool Clear(AActor* Source,FVector Start,AActor* End){
 FCollisionQueryParams P;P.AddIgnoredActor(Source);P.AddIgnoredActor(End);
 return !Source->GetWorld()->LineTraceTestByChannel(Start,End->GetActorLocation(),ECC_Visibility,P);
}
void Fit(USkeletalMeshComponent* Model,const FString& Name,bool FP){
 auto* Mesh=CrewLoad<USkeletalMesh>(Name+TEXT("/SK_")+Name+(FP?TEXT("_FP"):TEXT("_Body")));
 Model->SetSkeletalMesh(Mesh);
 if(!Mesh)return;
 const auto& R=Mesh->GetRefSkeleton();
 auto At=[&R](FName Key){
  FTransform T=FTransform::Identity;
  for(int I=R.FindBoneIndex(Key);I>=0;I=R.GetParentIndex(I))T*=R.GetRefBonePose()[I];
  return T.GetLocation();
 };
 FVector Right=At(TEXT("RightUpperArm"))-At(TEXT("LeftUpperArm"));
 Model->SetRelativeRotation(FRotator(0,90.-Right.Rotation().Yaw,0));
}
}
ACrewWalker::ACrewWalker(){
 Eyes=CreateDefaultSubobject<UCameraComponent>(TEXT("Eyes"));Eyes->SetupAttachment(GetCapsuleComponent());
 GetCapsuleComponent()->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
 Eyes->bUsePawnControlRotation=false;Eyes->SetRelativeLocation(FVector(0,0,74));Eyes->SetFieldOfView(94);
 Arms=CreateDefaultSubobject<USkeletalMeshComponent>(TEXT("Arms"));Arms->SetupAttachment(Eyes);Arms->SetOnlyOwnerSee(true);Arms->SetCastShadow(false);
 GetMesh()->SetOwnerNoSee(true);
 HeldCore=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("HeldCore"));
 HeldCore->SetupAttachment(Eyes);HeldCore->SetVisibility(false);HeldCore->SetOnlyOwnerSee(true);
 HeldCore->SetCollisionEnabled(ECollisionEnabled::NoCollision);HeldCore->SetCastShadow(false);
 Flash=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Muzzle"));
 Flash->SetupAttachment(GetCapsuleComponent());
 Flash->SetCastShadow(false);Flash->SetVisibility(false);
 Flash->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 Glow=CreateDefaultSubobject<UPointLightComponent>(TEXT("FlashLight"));
 Glow->SetupAttachment(Flash);Glow->SetVisibility(false);Glow->SetCastShadows(false);
 Glow->SetLightColor(FLinearColor(1.f,.49f,.12f));Glow->SetAttenuationRadius(170);
 for(auto* M:{GetMesh(),Arms.Get()}){
  M->SetCollisionEnabled(ECollisionEnabled::NoCollision);
  M->VisibilityBasedAnimTickOption=EVisibilityBasedAnimTickOption::AlwaysTickPoseAndRefreshBones;
 }
 Shell=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("SurgeShell"));
 HandGun=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("FPWeapon"));
 Magazine=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("FPMagazine"));
 BodyGun=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Weapon3P"));
 BodyMag=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Mag3P"));
 Pack=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("BackUnit"));
 for(auto* M:{HandGun.Get(),Magazine.Get(),BodyGun.Get(),BodyMag.Get(),Pack.Get(),Shell.Get()}){
  bool First=M==HandGun.Get()||M==Magazine.Get()||M==Shell.Get();
  M->SetupAttachment(First?Arms.Get():GetMesh());
  M->SetCollisionEnabled(ECollisionEnabled::NoCollision);M->SetOnlyOwnerSee(First);M->SetOwnerNoSee(!First);M->SetCastShadow(!First);
 }
}
FVector ACrewWalker::GetPawnViewLocation()const{
 return GetActorLocation()+FVector(0,0,bIsCrouched?43:74);
}
void ACrewWalker::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const{
 Super::GetLifetimeReplicatedProps(OutLifetimeProps);
 DOREPLIFETIME(ACrewWalker,Hero);DOREPLIFETIME(ACrewWalker,Equipped);DOREPLIFETIME(ACrewWalker,Ammo);
 DOREPLIFETIME(ACrewWalker,HP);DOREPLIFETIME(ACrewWalker,Armor);DOREPLIFETIME(ACrewWalker,Bonus);
 DOREPLIFETIME(ACrewWalker,ReadyQ);DOREPLIFETIME(ACrewWalker,ReadyF);DOREPLIFETIME(ACrewWalker,Scoped);
}
float ACrewWalker::Clock()const{
 auto* G=GetWorld()->GetGameState();return G?G->GetServerWorldTimeSeconds():GetWorld()->GetTimeSeconds();
}
FString ACrewWalker::Status()const{
 return FString::Printf(TEXT("%s   HP %d   Armor %d +%d   %s %d   |   Q %s %.1f   F %s %.1f"),Names[Hero],HP,Armor,Bonus,Equipped==3?TEXT("Surge-5"):Guns[Equipped],Ammo,Actions[Hero][0],FMath::Max(0.f,ReadyQ-Clock()),Actions[Hero][1],FMath::Max(0.f,ReadyF-Clock()));
}
void ACrewWalker::Renew(){
 HP=200;Armor=ArmorCap;Bonus=0;Busy=ReadyQ=ReadyF=Momentum=0;Task=0;Pending=false;Using=false;
 SlowEnd=Slow=HurtUntil=HitUntil=AimAlpha=ShieldEnd=0;
 FireControl={};Burst=Scoped=LocalAim=LastHead=false;
 BreakUntil=SpottedUntil=0;IncomingFrom=FVector::ZeroVector;
 PendingCase=-1;NextCase=0;
 for(int32 I=0;I<Casings.Num();++I){Flights[I].Life=0;Casings[I]->SetVisibility(false);}
 ShotTime=-10;ResetKick();Weapon=Equipped;
 Tube=TideSurge::Cycle{};
 for(int I=0;I<5;++I){Stock[I]=Crew::capacity[I];Reserve[I]=Crew::reserves[I];}
 Ammo=Stock[Equipped];GetCharacterMovement()->SetMovementMode(MOVE_Walking);Gesture(0,0);
}
void ACrewWalker::Ping_Implementation(FVector At,bool Warning){
 Points.Add(FPoint{At,Clock()+(Warning?1.8f:1.05f),Warning});
}
void ACrewWalker::Gesture_Implementation(int32 Code,float Length){
 Released=false;Pose=Code;Span=PoseLeft=Length;CurrentBody.Reset();CurrentFP.Reset();
 if(!Code&&Arena&&Arena->InPlan)Points.Reset();
}
void ACrewWalker::TubeChanged(TideSurge::Cycle::Stage Step,float Time){
 using C=TideSurge::Cycle;
 Task=Step==C::Ready?0:Step==C::Insert?13:Step==C::Rack?12:11;
 Ammo=Stock[3]=Tube.Count;
 if(Task==11||Task==12)Arena->Signal(Task==11?4:5,GetActorLocation());
 Gesture(Task,Time);
}
void ACrewWalker::Command_Implementation(int32 Code){
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||!Arena||!Match->CanAct(this))return;
 if(Code==8||Code==9){Scoped=Code==9;return;}
 if(Equipped==3&&Code==3){
  if(Task!=0&&Task!=11&&Task!=12&&Task!=13)return;
  if(Tube.reload(!Hero&&Clock()<Momentum)&&Tube.Phase==TideSurge::Cycle::Insert)
   TubeChanged(Tube.Phase,Tube.Duration());
  return;
 }
 if(Task)return;
 if(Code>=20&&Code<=24){
  int Index=Code-20;
  if(!Owns[Index]||Index==Equipped)return;
  Equipped=Weapon=Index;Ammo=Stock[Equipped];FireControl.cancel();ResetKick();Gesture(0,0);return;
 }
 if(Code==52&&Equipped==2&&!FireControl.remaining){
  Burst=!Burst;FireControl.burst=Burst;return;
 }
 if(Code==1||Code==2){
  float& CD=Code==1?ReadyQ:ReadyF;if(Clock()<CD)return;
  auto S=Crew::skills[Hero][Code-1];CD=Clock()+S.cooldown;
  Task=Code;Busy=S.duration;Trigger=S.event;Pending=true;DashVector=GetActorForwardVector();
  if(Hero==0&&Code==2)Arena->Signal(0,GetActorLocation());
 }else if(Code==3&&Ammo<Crew::capacity[Equipped]&&Reserve[Equipped]!=0){
  MagSound=false;Task=3;Busy=Crew::reload(Equipped,!Hero&&Clock()<Momentum);
  Sound(TEXT("reload"),.6f);
 }else return;
 if(Hero==0&&Code==1)Sound(TEXT("dash"));
 FireControl.cancel();Gesture(Task,Busy);
}
void ACrewWalker::Sound(const FString& Name,float Gain,bool Local){
 if(GetNetMode()==NM_DedicatedServer)return;
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||Match->Volume<=0)return;
 auto& Wave=Samples.FindOrAdd(Name);
 if(!Wave)Wave=LoadObject<USoundBase>(nullptr,*(TEXT("/Game/Tide/Audio/")+Name+TEXT(".")+Name));
 if(!Wave)return;
 if(IsPlayerControlled()&&IsLocallyControlled())UGameplayStatics::PlaySound2D(this,Wave,Gain*Match->Volume);
 else if(!Local){
  FVector Delta=UGameplayStatics::GetPlayerCameraManager(this,0)?
   UGameplayStatics::GetPlayerCameraManager(this,0)->GetCameraLocation()-GetActorLocation():FVector::ZeroVector;
  float Level=FMath::Clamp(1.f-float(Delta.Size())/3800.f,0.f,1.f);
  if(Level>0)UGameplayStatics::PlaySoundAtLocation(this,Wave,GetActorLocation(),Gain*Match->Volume*.55f*Level);
 }
}
void ACrewWalker::ResetKick(){
 Climb=Drift=Bloom=0;
 Spread=Crew::profiles[Equipped].hip;
}
FRotator ACrewWalker::ShotRotation() const{
 FRotator Aim=GetBaseAimRotation()+FRotator(Climb,Drift,0);
 return FMath::VRandCone(Aim.Vector(),FMath::DegreesToRadians(Spread)).Rotation();
}
bool ACrewWalker::Spend(int Gun){
 if(!Crew::valid(Gun)||HP<=0||Task||Gun!=Equipped||Ammo<=0)return false;
 Ammo=--Stock[Gun];
 return true;
}
void ACrewWalker::TriggerGun(bool Down){
 if(!HasAuthority())return;
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||!Arena||!Match->CanAct(this)||!Crew::valid(Equipped)||!Owns[Equipped]){FireControl.cancel();return;}
 bool Press=Down&&!FireControl.held;
 if(!Down)FireControl.held=false;
 if(Task&&!(Equipped==3&&Task==13)){
  FireControl.held=Down;FireControl.remaining=0;return;
 }
 if(Equipped==3&&Tube.Phase!=TideSurge::Cycle::Ready&&Tube.Phase!=TideSurge::Cycle::Insert)return;
 const double Now=GetWorld()->GetTimeSeconds();
 if(!FireControl.fire(Now,Equipped,Ammo,Press))return;
 if(Equipped==3){
  if(!Tube.fire())return;
  TubeChanged(Tube.Phase,Tube.Duration());
 }else{
  if(!Spend(Equipped))return;
  Gesture(Equipped==4&&Scoped?14:4,Equipped==4?7.f/30:.16f);
  if(Equipped==4)Arena->Signal(7,GetActorLocation());
  else {
   const TCHAR* Prefix[]={TEXT("shot_spark_"),TEXT("shot_rift_"),TEXT("shot_vesper_")};
   Sound(FString(Prefix[Equipped])+FString::FromInt(1+(FireControl.index%2)),.85f);
  }
 }
 ShotTime=float(Now);PendingCase=Equipped;
 Arena->FireProfile(this,Equipped);
 const auto& P=Crew::profiles[Equipped];
 Climb=FMath::Min(7.f,Climb+P.rise);
 Drift=FMath::Clamp(Drift+P.drift*P.pattern[FireControl.index%P.period],-3.f,3.f);
 Bloom=FMath::Min(Bloom+1.f,9.f);
}
void ACrewWalker::Impact(AActor* Other,int Gun,float Scale,FVector Point){
 if(!HasAuthority()||!Crew::valid(Gun))return;
 if(auto* D=Cast<ACrewDevice>(Other)){
  if(D->Kind==0&&D->Team!=Slot/5)D->Destroy();
  return;
 }
 auto* V=Cast<ACrewWalker>(Other);
 if(!V||V->HP<=0||V->Slot/5==Slot/5)return;
 auto* Capsule=V->GetCapsuleComponent();
 const FVector Delta=Point-V->GetActorLocation();
 auto Part=Crew::zone(.5f+float(Delta.Z)/(2*Capsule->GetScaledCapsuleHalfHeight()),
  float(FVector::DotProduct(Delta,V->GetActorRightVector()))/Capsule->GetScaledCapsuleRadius());
 int Amount=Crew::hit(Gun,float(FVector::Distance(GetPawnViewLocation(),Point))*.01f,Part,Scale);
 if(Amount<=0)return;
 const bool Protected=V->Armor+V->Bonus>0;
 float Now=GetWorld()->GetTimeSeconds();
 Crew::hurt(Amount,V->HP,V->Armor,V->Bonus);
 V->Slow=Crew::slow(Gun,Protected);
 V->SlowEnd=Now+Crew::profiles[Gun].slowSeconds;
 V->HurtUntil=Now+.28f;
 V->IncomingFrom=GetActorLocation();
 if(Protected&&V->Armor+V->Bonus==0)BreakUntil=Now+.65f;
 V->Regen=Clock()+(V->Hero==1?2:4);
 const bool NewHit=HitUntil<Now+.18f;
 LastHead=Part==Crew::Zone::Head||(!NewHit&&LastHead);
 HitUntil=Now+.19f;
 if(NewHit){
  Sound(LastHead?TEXT("crit"):TEXT("ping"),.43f,true);
  if(Protected)V->Sound(V->Armor+V->Bonus?TEXT("shield_hit"):TEXT("shield_break"),.55f);
 }
 if(!V->HP){
  V->Using=false;V->Pending=false;V->Task=5;V->Busy=3;V->FireControl.cancel();
  V->GetCharacterMovement()->DisableMovement();V->Gesture(5,3);
  if(!Hero)Momentum=Clock()+5;
  if(auto* Match=ACoreBreak::Get(GetWorld()))Match->Killed(V,this);
 }else if(!V->Task)V->Gesture(10,.25f);
}
void ACrewWalker::Release(int Skill){
 if(!Hero){if(Skill==2)HP=Crew::heal(HP);return;}
 const FVector Base=GetActorLocation(),Eye=GetPawnViewLocation(),Dir=GetBaseAimRotation().Vector();
 FCollisionQueryParams P;P.AddIgnoredActor(this);FHitResult Hit;
 ACrewWalker* Ally=this;
 FVector Start=Base,End=Base;
 int Type=0;
 if(Hero==1){
  double Score=.78;
  for(TActorIterator<ACrewWalker> It(GetWorld());It;++It){
   if(It->HP<=0||It->Slot/5!=Slot/5)continue;
   FVector Delta=It->GetActorLocation()-Base;
   if(*It!=this&&!Clear(this,Eye,*It))continue;
   if(Skill==2){
    if(Delta.Size()<=800){It->Bonus=25;It->ShieldEnd=Clock()+5;}
   }else if(Delta.Size()<=1200&&It->HP<200){
    double Dot=FVector::DotProduct(Delta.GetSafeNormal(),Dir);
    if(Dot>Score){Ally=*It;Score=Dot;}
   }
  }
  if(Skill==2){Arena->Signal(0,Base);return;}
  Type=1;Start=Base+FVector(0,0,45)-GetActorRightVector()*38;End=Ally->GetActorLocation();
 }else if(Skill==1){
  FVector Front=Base+GetActorForwardVector()*85;
  if(GetWorld()->LineTraceTestByChannel(Base,Front,ECC_Visibility,P))return;
  if(!GetWorld()->LineTraceSingleByChannel(Hit,Front,Front-FVector(0,0,160),ECC_Visibility,P)||Hit.ImpactNormal.Z<.65||Cast<APawn>(Hit.GetActor()))return;
  End=Start=Hit.ImpactPoint+FVector(0,0,10);
  for(TActorIterator<ACrewDevice> It(GetWorld());It;++It)if(It->Kind==0&&It->GetOwner()==this)It->Destroy();
 }else{
  Type=2;Start=Eye;End=Eye+Dir*3200;
  if(GetWorld()->LineTraceSingleByChannel(Hit,Eye,End,ECC_Visibility,P))End=Hit.ImpactPoint-Dir*3;
 }
 FActorSpawnParameters Params;Params.Owner=this;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
 if(auto* D=GetWorld()->SpawnActor<ACrewDevice>(Start,Dir.Rotation(),Params)){
  D->Kind=Type;D->Team=Slot/5;D->Target=Ally;D->Origin=Start;D->Goal=End;D->Display();D->SetLifeSpan(Type?2:12);D->ForceNetUpdate();
 }
}
void ACrewWalker::Act(float Dt){
 if(Clock()>=ShieldEnd)Bonus=0;
 if(HP>0&&Armor<ArmorCap&&Clock()>=Regen){++Armor;Regen=Clock()+.1f;}
 if(!Task)return;
 if(Task>=11&&Task<=13){
  int PreviousCount=Tube.Count;
  Tube.advance(Dt,[this](TideSurge::Cycle::Stage Step,float Time){TubeChanged(Step,Time);});
  if(Tube.Count>PreviousCount)Arena->Signal(6,GetActorLocation());
  Ammo=Stock[3]=Tube.Count;
  return;
 }
 if(Task==1&&!Hero){
  FHitResult H;
  AddActorWorldOffset(DashVector*(500.f*FMath::Min(Dt,Busy)/.17f),true,&H);
  if(H.bBlockingHit)DashVector=FVector::ZeroVector;
 }
 Trigger-=Dt;Busy-=Dt;
 if(Task==3&&Equipped==4&&!MagSound&&Busy<=Span*(16.f/66)){
  MagSound=true;Arena->Signal(8,GetActorLocation());
 }
 if(Pending&&Trigger<=0){Pending=false;Release(Task);}
 if(Busy>0)return;
 if(Task==3){
  Ammo=Stock[Equipped]=Crew::refill(Equipped,Ammo,Reserve[Equipped]);
 }
 if(Task==5)return;
 Task=0;
}
ACrewDevice::ACrewDevice(){
 bReplicates=true;SetReplicateMovement(true);PrimaryActorTick.bCanEverTick=true;
 Shape=CreateDefaultSubobject<USphereComponent>(TEXT("Envelope"));SetRootComponent(Shape);Shape->InitSphereRadius(15);
 Shape->SetCollisionResponseToAllChannels(ECR_Ignore);Shape->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);Shape->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 Visual=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Device"));Visual->SetupAttachment(Shape);Visual->SetCollisionEnabled(ECollisionEnabled::NoCollision);
}
void ACrewDevice::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps)const{
 Super::GetLifetimeReplicatedProps(OutLifetimeProps);DOREPLIFETIME(ACrewDevice,Kind);
}
void ACrewDevice::Display(){
 Visual->SetStaticMesh(Gear(Kind==0?TEXT("Sensor"):Kind==1?TEXT("Drone"):TEXT("Probe")));
 if(!Kind){Shape->SetCollisionEnabled(ECollisionEnabled::QueryOnly);SetActorRotation(FRotator::ZeroRotator);}
}
void ACrewDevice::Tick(float Dt){
 Super::Tick(Dt);if(!HasAuthority()||Kind<0)return;
 Age+=Dt;
 if(Kind){
  if(Kind==1){
   if(!Target.IsValid()||Target->HP<=0){Destroy();return;}
   Goal=Target->GetActorLocation()+FVector(0,0,45);
  }
  float T=FMath::Min(1.f,Age/(Kind==1?.5f:FMath::Max(.01f,float(FVector::Distance(Goal,Origin))/3000.f)));
  FVector Pos=FMath::Lerp(Origin,Goal,T);
  if(Kind==1)Pos.Z+=65*FMath::Sin(PI*T);
  FCollisionQueryParams P;P.AddIgnoredActor(this);P.AddIgnoredActor(GetOwner());
  if(Kind==1)P.AddIgnoredActor(Target.Get());
  FHitResult H;
  if(GetWorld()->LineTraceSingleByChannel(H,GetActorLocation(),Pos,ECC_Visibility,P)){
   if(Kind==1){Destroy();return;}
   Pos=H.ImpactPoint+H.ImpactNormal*3;T=1;
  }
  SetActorLocation(Pos);
  if(T<1)return;
  if(Kind==1){Target->HP=Crew::heal(Target->HP);Destroy();return;}
 }
 if(Age<NextPulse)return;
 NextPulse=Age+.8f;
 for(TActorIterator<ACrewWalker> It(GetWorld());It;++It){
  if(It->HP<=0||It->Slot/5==Team||GetDistanceTo(*It)>(Kind?1000:700))continue;
  if(!Kind&&It->GetVelocity().Size2D()<15)continue;
  if(!Clear(this,GetActorLocation(),*It))continue;
  const float MarkUntil=float(GetWorld()->GetTimeSeconds())+(Kind==0?1.5f:3.f);
  It->SpottedUntil=FMath::Max(It->SpottedUntil,MarkUntil);
  for(TActorIterator<ACrewWalker> Friend(GetWorld());Friend;++Friend)
   if(Friend->Slot/5==Team)Friend->Ping(It->GetActorLocation(),false);
 }
 if(Kind)Destroy();
}
void ACrewWalker::Play(bool First,const FString& Name,bool Loop,float Length){
 FString& Current=First?CurrentFP:CurrentBody;
 if(Current==Name)return;
 bool StayScoped=First&&Current==TEXT("ScopedFire_Orion")&&Name==TEXT("Aim_Orion");
 Current=Name;
 FString Path=FString(Names[Hero])+(First?TEXT("/FP/"):TEXT("/Body/"))+Name;
 auto& Seq=Sequences.FindOrAdd(Path);
 if(!Seq)Seq=CrewLoad<UAnimSequence>(Path);
 if(!Seq)return;
 auto* M=First?Arms.Get():GetMesh();
 M->PlayAnimation(Seq.Get(),Loop);if(StayScoped)M->SetPosition(Seq->GetPlayLength(),false);M->SetPlayRate(Length>0?Seq->GetPlayLength()/Length:1.f);
}
void ACrewWalker::Animate(float Dt){
 const bool First=IsLocallyControlled()&&IsPlayerControlled();
 const float SinceShot=GetWorld()->GetTimeSeconds()-ShotTime;
 const float Kick=FMath::Clamp(1.f-SinceShot/.115f,0.f,1.f);
 if(Loaded!=Hero){
  GetMesh()->EmptyOverrideMaterials();
  Fit(GetMesh(),Names[Hero],false);
  if(First){
   Fit(Arms,Names[Hero],true);
   // Evaluate immediately before reading weapon sockets; never advance the
   // same animation again in the regular component tick.
   Arms->SetComponentTickEnabled(false);
   Arms->SetRelativeScale3D(FVector(.65));
  }
  LastTeam=-1;
  GetMesh()->SetRelativeLocation(FVector(0,0,-GetCapsuleComponent()->GetUnscaledCapsuleHalfHeight()));
  CacheInitialMeshOffset(GetMesh()->GetRelativeLocation(),GetMesh()->GetRelativeRotation());
  Pack->SetStaticMesh(Gear(TEXT("Shield")));CurrentBody.Reset();CurrentFP.Reset();Loaded=Hero;
 }
 if(Slot>=0&&LastTeam!=Slot/5){
  LastTeam=Slot/5;
  GetMesh()->SetVectorParameterValueOnMaterials(TEXT("TeamTint"),
   LastTeam==0?FVector(.045,.94,.90):FVector(1,.24,.035));
 }
 FString G=Guns[Equipped];
 if(Shown!=Equipped){
  for(auto* M:{HandGun.Get(),BodyGun.Get()})M->SetStaticMesh(Gear(G));
  for(auto* M:{Magazine.Get(),BodyMag.Get()})M->SetStaticMesh(Gear(G+(Equipped==3?TEXT("_Pump"):TEXT("_Mag"))));
  Shell->SetStaticMesh(Equipped==3?Gear(TEXT("Surge_Shell")):nullptr);
  Shell->SetVisibility(false);Shown=Equipped;
 }
 Eyes->SetRelativeLocation(FVector(0,0,bIsCrouched?43:74));
 if(First){
  Eyes->SetWorldRotation(GetBaseAimRotation()+FRotator(Climb,Drift,0));
  Eyes->SetFieldOfView(FMath::Lerp(94.f,Equipped==4?46.f:76.f,AimAlpha));
  Arms->SetRelativeLocation(FVector(-Kick*(2.f-AimAlpha),0,.45f*Kick));
 }
 GetMesh()->SetRelativeLocation(FVector(0,0,-GetCapsuleComponent()->GetUnscaledCapsuleHalfHeight()));
 auto Legacy=[this](const TCHAR* N){return FString(Hero?TEXT("Body01_"):TEXT(""))+N;};
 bool Falling=GetCharacterMovement()->IsFalling();
 if(Falling&&!WasAir)Air=0;
 if(Falling)Air+=Dt;
 if(!Falling&&WasAir)Landing=.25f;
 WasAir=Falling;Landing-=Dt;
 int P=HP<=0?5:PoseLeft>0?Pose:0;
 FString Body,FP=Scoped?TEXT("Aim"):TEXT("Grip");
 bool Loop=false;float Duration=0;
 if(P==5)Body=Legacy(TEXT("Death"));
 else if(P==1||P==2){Body=FP=Actions[Hero][P-1];Duration=Span;}
 else if(P>=11&&P<=13){
  FP=P==11?TEXT("Fire"):P==12?TEXT("Pump"):TEXT("Insert");
  Body=Legacy(P==13?TEXT("Reload"):P==12?TEXT("Aim"):TEXT("Fire"));Duration=Span;
 }
 else if(P==14&&Equipped==4){FP=TEXT("ScopedFire");Body=Legacy(TEXT("Fire"));Duration=Span;}
 else if(P==3||P==4){FP=P==3?TEXT("Reload"):TEXT("Fire");Body=Legacy(*FP);Duration=Span;}
 else if(P==6||P==7){Body=Legacy(P==6?TEXT("Plant"):TEXT("Defuse"));Duration=Span;}
 else if(P==10)Body=Legacy(TEXT("Hit"));
 else if(Falling){Loop=Air>.23f;Body=Loop?TEXT("AirLoop"):Hero?TEXT("JumpStart"):TEXT("Jump");if(!Loop)Duration=.23f;}
 else if(Landing>0){Body=TEXT("Land");Duration=.25f;}
 else{
  FVector V=GetActorTransform().InverseTransformVectorNoScale(GetVelocity());Loop=true;
  if(bIsCrouched)Body=V.Size2D()>12?TEXT("CrouchWalk"):TEXT("CrouchIdle");
  else if(V.Size2D()<12){Body=Scoped?Legacy(TEXT("Aim")):FString(TEXT("Idle"));Loop=!Scoped;}
  else if(V.Size2D()>560)Body=TEXT("Sprint");
  else if(FMath::Abs(V.Y)>FMath::Abs(V.X))Body=V.Y<0?TEXT("StrafeLeft"):TEXT("StrafeRight");
  else Body=V.X<0?TEXT("WalkBackward"):Hero?TEXT("WalkForward"):TEXT("Walk");
 }
 Play(false,Body,Loop,Duration);
 if(First){
  FString Suffix=Equipped>=3&&(P==1||P==2)?FString(TEXT("Vesper72")):G;
  const bool CorePose=P==6||P==7;
  if(CorePose){
   Play(true,TEXT("MagazineGrip"),false,.24f);
   if(!HeldCore->GetStaticMesh()){
    auto* Device=LoadObject<UStaticMesh>(nullptr,TEXT("/Game/Tide/Gear/SM_Core.SM_Core"));
    if(Device){
     HeldCore->SetStaticMesh(Device);
     double Size=25./FMath::Max(1.e-4,Device->GetBoundingBox().GetSize().GetMax());
     HeldCore->SetRelativeScale3D(FVector(Size));
     HeldCore->SetRelativeLocation(FVector(42,0,-12)-Device->GetBoundingBox().GetCenter()*Size);
    }
   }
  }else{
   if(AimAlpha>0&&(P==0||P==10||(P==4&&Equipped<3)))FP=TEXT("Aim");
   float Length=FP==TEXT("Aim")?Crew::profiles[Equipped].aimSeconds:
      ((P>=1&&P<=4)||(P>=11&&P<=14)?Span:0);
   Play(true,FP+TEXT("_")+Suffix,false,Length);
   if(FP==TEXT("Aim")){
    Arms->SetPlayRate(0);
    const FString AimPath=FString(Names[Hero])+TEXT("/FP/")+CurrentFP;
    auto* Clip=Sequences.Find(AimPath);
    if(Clip&&Clip->Get())Arms->SetPosition((*Clip)->GetPlayLength()*AimAlpha,false);
   }
  }
  Arms->TickAnimation(Dt,false);
  Arms->RefreshBoneTransforms();
  HeldCore->SetVisibility(HP>0&&CorePose);
  auto Loc=[this](FName Key){return Arms->GetSocketLocation(Key);};
  FVector Base=Loc(TEXT("WeaponSocket")),Front=Loc(TEXT("WSFront"))-Base,Top=Loc(TEXT("WSTop"))-Base;
  bool Valid=HP>0&&!CorePose&&Front.Size()>1&&Top.Size()>1;
  Arms->SetVisibility(HP>0);HandGun->SetVisibility(Valid);Magazine->SetVisibility(Valid);
  float Phase=Span>0?1.f-PoseLeft/Span:0.f;
  Shell->SetVisibility(Valid&&Equipped==3&&P==13&&Phase>=.28f&&Phase<.735f);
  if(Valid){
   auto R=FRotationMatrix::MakeFromXZ(Front,Top).Rotator();
   HandGun->SetWorldLocationAndRotation(Base,R);FVector TargetPoint=Loc(TEXT("MagazineTarget"));
   if(Equipped==4&&(P==1||P==2))TargetPoint=Base+R.RotateVector(FVector(14.4,0,1.1));
   FQuat MagRotation=R.Quaternion();
   if(P==3&&Equipped!=3){
    // MagazineTarget follows the authored extraction. Release into a free
    // ballistic arc, then reuse the mesh below frame on the belt reach.
    FTransform Eye=Eyes->GetComponentTransform();
    if(Phase>=.37f&&Phase<.54f){
     if(!Released){
      ThrowStart=Eye.InverseTransformPosition(TargetPoint);
      ThrowTurn=Eye.GetRotation().Inverse()*MagRotation;
      Released=true;
     }
     float T=(Phase-.37f)*Span;
     TargetPoint=Eye.TransformPosition(ThrowStart+FVector(49*T,-285*T,68*T-490*T*T));
     MagRotation=Eye.GetRotation()*FQuat(FVector(1,.35,-.28).GetSafeNormal(),
      FMath::DegreesToRadians(740*T))*ThrowTurn;
    }else if(Phase>=.54f&&Phase<.69f){
     float Ease=FMath::SmoothStep(.54f,.69f,Phase);
     TargetPoint=FMath::Lerp(Eye.TransformPosition(FVector(13,-22,-57)),TargetPoint,Ease);
    }
   }
   Magazine->SetWorldLocationAndRotation(Equipped==3&&P!=12?Base:TargetPoint,MagRotation);
   if(Equipped==3)Shell->SetWorldLocationAndRotation(TargetPoint,R);
  }
 }
 const bool VisibleGun=HP>0&&P!=6&&P!=7;
 BodyGun->SetVisibility(VisibleGun);BodyMag->SetVisibility(VisibleGun);
 Pack->SetVisibility(HP>0&&Armor+Bonus>0);
 FRotator R=GetActorRotation();
 R.Pitch=FMath::Clamp(FRotator::NormalizeAxis(GetBaseAimRotation().Pitch),-65.,65.)+Kick*3;
 FVector Hand=GetMesh()->GetSocketLocation(TEXT("RightHand"))+R.RotateVector(FVector(5.5,-4.5,0));
 BodyGun->SetWorldLocationAndRotation(Hand,R);
 if(Equipped==3){
  float Slide=P==12&&Span>0?FMath::Square(FMath::Sin(PI*PoseLeft/Span)):0.f;
  BodyMag->SetWorldLocationAndRotation(Hand-R.Vector()*8.9*Slide,R);
 }else if(Equipped==4){
  float T=P==3&&Span>0?1.f-PoseLeft/Span:0.f;
  float Pull=FMath::Clamp(FMath::Min((T-.29f)/.15f,(.75f-T)/.15f),0.f,1.f);
  BodyMag->SetWorldLocationAndRotation(Hand+R.RotateVector(FVector(14.4+Pull*1.4,-Pull*6,1.1-Pull*16.4)),R);
 }else BodyMag->SetWorldLocationAndRotation(Hand+R.RotateVector(Equipped==0?FVector(.572,0,2.2):Equipped==1?FVector(11.2,0,3.3):FVector(15.6,0,3.6)),R);
 if(P==3&&Equipped!=3&&Span>0){
  float T=1-PoseLeft/Span;
  float Reach=FMath::SmoothStep(.18f,.31f,T)*(1-FMath::SmoothStep(.66f,.81f,T));
  BodyMag->SetWorldLocation(FMath::Lerp(BodyMag->GetComponentLocation(),
   GetMesh()->GetSocketLocation(TEXT("LeftHand")),Reach));
 }
 Pack->SetWorldLocationAndRotation(GetMesh()->GetSocketLocation(TEXT("ShieldSocket")),GetActorRotation());
 const bool Lit=SinceShot>=0&&SinceShot<.043f&&VisibleGun;
 Flash->SetVisibility(Lit);Glow->SetVisibility(Lit);
 if(Lit){
  if(!Flash->GetStaticMesh()){
   Flash->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere")));
   Flash->SetMaterial(0,Arena->Paint(TEXT("Gold")));
  }
  auto* Barrel=First?HandGun.Get():BodyGun.Get();
  constexpr float MuzzleHeight[]={6.28f,6.9f,8.77f,8.7f,7.7f};
  double Length=Barrel->GetStaticMesh()?Barrel->GetStaticMesh()->GetBoundingBox().Max.X:35.;
  FVector Muzzle=Barrel->GetComponentTransform().TransformPosition(FVector(Length+4,0,MuzzleHeight[Equipped]));
  Flash->SetWorldLocationAndRotation(Muzzle,Barrel->GetComponentQuat());
  const float Fade=1.f-SinceShot/.043f;
  Flash->SetWorldScale3D(FVector(.16,.042,.042)*(.5f+Fade*.5f));
  Glow->SetIntensity(150*Fade);
 }
 AnimateBrass(Dt,First?HandGun.Get():BodyGun.Get());
 PoseLeft-=Dt;
}
void ACrewWalker::AnimateBrass(float Dt,UStaticMeshComponent* GunMesh){
 // Camera and body sockets are sampled before ejection. Cases then fly
 // independently in world space, without affecting bullet traces or movement.
 for(int32 I=0;I<Casings.Num();++I){
  auto& C=Flights[I];
  if(C.Life<=0)continue;
  C.Life-=Dt;
  if(C.Life<=0){Casings[I]->SetVisibility(false);continue;}
  FVector Gravity(0,0,GetWorld()->GetGravityZ());
  FVector End=C.Position+Dt*(C.Velocity+Gravity*(.5f*Dt));
  C.Velocity+=Gravity*Dt;
  FHitResult Hit;
  FCollisionQueryParams Query;
  Query.AddIgnoredActor(this);
  if(GetWorld()->LineTraceSingleByChannel(Hit,C.Position,End,ECC_Visibility,Query)){
   if(C.Bounced){C.Life=0;Casings[I]->SetVisibility(false);continue;}
   C.Bounced=true;
   End=Hit.ImpactPoint+Hit.ImpactNormal;
   C.Velocity=C.Velocity.MirrorByVector(Hit.ImpactNormal)*.38;
  }
  C.Position=End;
  C.Turn=FQuat(FVector(.4,.8,.2).GetSafeNormal(),Dt*(C.Bounced?10.f:23.f))*C.Turn;
  Casings[I]->SetWorldLocationAndRotation(C.Position,C.Turn);
 }
 if(PendingCase<0)return;
 const int32 Gun=PendingCase;PendingCase=-1;
 const int32 I=NextCase;
 if(!Casings.IsValidIndex(I)){
  auto* CasingMesh=NewObject<UStaticMeshComponent>(this);
  CasingMesh->SetupAttachment(GetRootComponent());
  CasingMesh->SetAbsolute(true,true,true);
  CasingMesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
  CasingMesh->SetGenerateOverlapEvents(false);CasingMesh->SetCastShadow(false);
  CasingMesh->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder")));
  CasingMesh->RegisterComponent();
  Casings.Add(CasingMesh);
 }
 NextCase=(NextCase+1)%UE_ARRAY_COUNT(Flights);
 // Centimetres from the authored WeaponSocket, not from the muzzle.
 const FVector Port[]={{2,2,6.4},{8,3.8,7.7},{6.1,4,11.5},{8,4,8.7},{6,4,7.7}};
 constexpr float Length[]={2.1f,2.4f,4.5f,6.6f,5.1f};
 const float Diameter=Gun==3?2.1f:1.15f;
 const auto& Mount=GunMesh->GetComponentTransform();
 auto& C=Flights[I];
 C.Position=Mount.TransformPosition(Port[Gun]);
 C.Turn=Mount.GetRotation()*FQuat(FVector::RightVector,PI*.5f);
 C.Velocity=GetVelocity()+Mount.TransformVectorNoScale(FVector(-40,173+I%4*16,136+I%5*12));
 C.Life=1.28f;C.Bounced=false;
 auto* CasingMesh=Casings[I].Get();
 CasingMesh->SetMaterial(0,Arena->Paint(Gun==3?TEXT("Chip"):TEXT("Gold")));
 CasingMesh->SetWorldScale3D(FVector(Diameter,Diameter,Length[Gun])*.01);
 CasingMesh->SetWorldLocationAndRotation(C.Position,C.Turn);
 CasingMesh->SetVisibility(true);
}
void ACrewWalker::Tick(float Dt){
 Super::Tick(Dt);
 if(!Arena||!Crew::valid(Equipped)||Hero<0||Hero>=3)return;
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||Match->Paused)return;
 const bool Allow=Match->CanAct(this);
 const bool First=IsLocallyControlled()&&IsPlayerControlled();
 if(!Allow){FireControl.cancel();Scoped=LocalAim=false;}
 if(HasAuthority()&&HP>0&&Allow)Act(Dt);
 Points.RemoveAll([this](const FPoint& Pt){return Pt.End<Clock();});
 auto* PC=First&&Allow?Cast<APlayerController>(GetController()):nullptr;
 bool Down=false;
 if(PC){
  auto Press=[PC](FKey Key){return PC->WasInputKeyJustPressed(Key);};
  const FKey Keys[]={EKeys::One,EKeys::Two,EKeys::Three,EKeys::Seven,EKeys::Eight};
  for(int I=0;I<5;I++)if(Press(Keys[I]))Command(20+I);
  if(Press(EKeys::Gamepad_FaceButton_Top)){
   for(int I=1;I<5;I++)if(Owns[(Equipped+I)%5]){Command(20+(Equipped+I)%5);break;}
  }
  if(Press(EKeys::Q)||Press(EKeys::Gamepad_LeftShoulder))Command(1);
  if(Press(EKeys::F)||Press(EKeys::Gamepad_RightShoulder))Command(2);
  if(Press(EKeys::R)||Press(EKeys::Gamepad_FaceButton_Left))Command(3);
  if(Press(EKeys::V)||Press(EKeys::Gamepad_DPad_Up))Command(52);
  bool ADS=PC->IsInputKeyDown(EKeys::RightMouseButton)||PC->GetInputAnalogKeyState(EKeys::Gamepad_LeftTriggerAxis)>.35f;
  if(ADS!=LocalAim){LocalAim=ADS;Command(ADS?9:8);}
  Down=PC->IsInputKeyDown(EKeys::LeftMouseButton)||PC->GetInputAnalogKeyState(EKeys::Gamepad_RightTriggerAxis)>.35f;
 }
 const auto& P=Crew::profiles[Equipped];
 const float Now=GetWorld()->GetTimeSeconds();
 const bool Focus=Scoped&&Task!=3&&Task!=13;
 AimAlpha=FMath::FInterpConstantTo(AimAlpha,Focus?1.f:0.f,Dt,1.f/P.aimSeconds);
 auto* Movement=GetCharacterMovement();
 const float Factor=P.move*(Now<SlowEnd?1-Slow:1);
 Movement->MaxWalkSpeedCrouched=245*Factor;
 Movement->MaxWalkSpeed=Focus?245*Factor:(LocalSprint?700:470)*Factor;
 Climb=FMath::FInterpConstantTo(Climb,0.f,Dt,P.recovery);
 Drift=FMath::FInterpConstantTo(Drift,0.f,Dt,P.recovery);
 Bloom=FMath::Max(0.f,Bloom-Dt*P.recovery);
 Spread=Crew::spread(Equipped,AimAlpha,float(GetVelocity().Size2D())*.01f,Movement->IsFalling(),Bloom);
 if(PC)TriggerGun(Down);
 if(GetNetMode()!=NM_DedicatedServer)Animate(Dt);
}
