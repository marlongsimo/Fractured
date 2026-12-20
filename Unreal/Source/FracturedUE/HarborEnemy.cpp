#include "HarborEnemy.h"
#include "BakedMesh.h"
#include "CombatRules.h"
#include "CollisionShape.h"
#include "FracturedCharacter.h"
#include "HarborAudio.h"
#include "Components/CapsuleComponent.h"
#include "Components/SceneComponent.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/GameStateBase.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Net/UnrealNetwork.h"

namespace HarborBot
{
    enum EAction : uint8 { Idle, Walk, Aim, Fire, Reload, Down };
    constexpr int32 VectorsPerFrame = 33;
    constexpr int32 Frames = 68;
    // One segment per animated capsule, following bake_enemy.py.
    constexpr float Radii[] = {11.6f,17.3f,14.5f,7.5f,6,9.3f,7.5f,5.7f,7.5f,6,9.3f,7.5f,5.7f};
    constexpr int32 Parts[] = {1,0,4,2,2,3,3,3,2,2,3,3,3};

    float Frame(uint8 Action, float Age, float ReloadDuration)
    {
        switch (Action)
        {
        case Walk: return 9 + 12 * FMath::Fmod(Age * (30.f/32.f), 1.f);
        case Aim: return 22 + 4 * FMath::Min(1.f, Age/.4f);
        case Fire: return 27 + 5 * FMath::Min(1.f, Age/.30f);
        case Reload: return 33 + 18 * FMath::Min(1.f, Age/ReloadDuration);
        case Down: return 52 + 15 * FMath::Min(1.f, Age/1.5f);
        default: return 8 * FMath::Fmod(Age/3.f, 1.f);
        }
    }
}

AHarborEnemy::AHarborEnemy()
{
    PrimaryActorTick.bCanEverTick = true;
    bReplicates = true;
    SetReplicateMovement(true);
    SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Feet")));
    Body = CreateDefaultSubobject<UBakedMesh>(TEXT("Vex"));
    Rifle = CreateDefaultSubobject<UBakedMesh>(TEXT("Vesper"));
    Magazine = CreateDefaultSubobject<UBakedMesh>(TEXT("Magazine"));
    Emitter = CreateDefaultSubobject<UBakedMesh>(TEXT("ShieldEmitter"));
    for (UBakedMesh* Part : {Body.Get(), Rifle.Get(), Magazine.Get(), Emitter.Get()})
    {
        Part->SetupAttachment(GetRootComponent());
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    }
    for (int32 I=0; I<int32(UE_ARRAY_COUNT(HarborBot::Radii)); ++I)
    {
        auto* Zone = CreateDefaultSubobject<UCapsuleComponent>(*FString::Printf(TEXT("HitArea%d"),I));
        Zone->SetupAttachment(GetRootComponent());
        Zone->SetGenerateOverlapEvents(false);
        Zone->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
        Zone->SetCollisionResponseToAllChannels(ECR_Ignore);
        Zone->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
        Zones.Add(Zone);
    }
}

void AHarborEnemy::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const
{
    Super::GetLifetimeReplicatedProps(OutLifetimeProps);
    DOREPLIFETIME(AHarborEnemy,Health);
    DOREPLIFETIME(AHarborEnemy,Shield);
    DOREPLIFETIME(AHarborEnemy,Action);
    DOREPLIFETIME(AHarborEnemy,ActionTime);
}

double AHarborEnemy::Clock() const
{
    const AGameStateBase* State = GetWorld()->GetGameState();
    return State ? State->GetServerWorldTimeSeconds() : GetWorld()->GetTimeSeconds();
}

bool AHarborEnemy::LoadData()
{
    const FString Dir = FPaths::ProjectContentDir()/TEXT("Baked/Enemy");
    TArray<FString> Rows, Fields;
    if (!FFileHelper::LoadFileToStringArray(Rows,*(Dir/TEXT("Poses.csv"))) || Rows.Num()!=HarborBot::Frames)
        return false;
    for (const FString& Row : Rows)
    {
        Row.ParseIntoArray(Fields,TEXT(","),false);
        if (Fields.Num()!=3*HarborBot::VectorsPerFrame) return false;
        for (int32 I=0; I<Fields.Num(); I+=3)
            Poses.Emplace(FCString::Atof(*Fields[I]),FCString::Atof(*Fields[I+1]),FCString::Atof(*Fields[I+2]));
    }
    // Generated from the same Vesper72.json as the Unity build.
    if (!FFileHelper::LoadFileToStringArray(Rows,*(Dir/TEXT("Vesper72.csv"))) || Rows.Num()<3) return false;
    Rows[0].ParseIntoArray(Fields,TEXT(","),false);
    if (Fields.Num()!=8 || FCString::Atof(*Fields[0])<=0) return false;
    Interval=60.f/FCString::Atof(*Fields[0]);
    Capacity=Rounds=FCString::Atoi(*Fields[1]);
    ReloadSeconds=FCString::Atof(*Fields[2]);
    RangeCm=100.f*FCString::Atof(*Fields[3]);
    for (int32 I=1; I<=4; ++I) Multipliers[I]=FCString::Atof(*Fields[3+I]);
    for (int32 I=1; I<Rows.Num(); ++I)
    {
        Rows[I].ParseIntoArray(Fields,TEXT(","),false);
        if (Fields.Num()!=2) return false;
        Curve.Emplace(100.f*FCString::Atof(*Fields[0]),FCString::Atof(*Fields[1]));
        if (I>1 && Curve.Last().X<=Curve[I-2].X) return false;
    }
    return Capacity>0 && ReloadSeconds>0 && RangeCm>0;
}

void AHarborEnemy::BeginPlay()
{
    Super::BeginPlay();
    Origin=GetActorLocation();
    SpawnHeading=GetActorRotation();
    if (!LoadData() || (GetNetMode()!=NM_DedicatedServer &&
        (!Body->LoadMesh(TEXT("Enemy/Vex")) || !Rifle->LoadMesh(TEXT("Enemy/Vesper")) ||
         !Magazine->LoadMesh(TEXT("Enemy/Magazine")) || !Emitter->LoadMesh(TEXT("Enemy/Shield")))))
    {
        UE_LOG(LogTemp,Error,TEXT("Enemy data incomplete. Run Tools/bake_enemy.py from the repository root."));
        SetActorEnableCollision(false);
        SetActorHiddenInGame(true);
        SetActorTickEnabled(false);
        return;
    }
    if (HasAuthority()) ActionTime=Clock();
    UpdatePose(Clock());
}

void AHarborEnemy::UpdatePose(double Now)
{
    const float Frame=HarborBot::Frame(Action,FMath::Max(0.f,float(Now-ActionTime)),ReloadSeconds);
    const int32 A=FMath::FloorToInt(Frame);
    const int32 B=FMath::Min(A+1,HarborBot::Frames-1);
    auto Point=[&](int32 J)
    {
        return FMath::Lerp(Poses[A*HarborBot::VectorsPerFrame+J],Poses[B*HarborBot::VectorsPerFrame+J],double(Frame-A));
    };
    if (GetNetMode()!=NM_DedicatedServer)
    {
        Body->Pose(Frame);
        const FRotator Grip=FRotationMatrix::MakeFromXZ(Point(1),Point(2)).Rotator();
        Rifle->SetRelativeLocationAndRotation(Point(0),Grip);
        Magazine->SetRelativeLocationAndRotation(Point(3),Grip);
        Emitter->SetRelativeLocationAndRotation(Point(4),FRotationMatrix::MakeFromXZ(Point(5),Point(6)).Rotator());
        Emitter->SetVisibility(Shield>0 && Health>0);
        const bool bEquipped=Health>0 || Now-ActionTime<.32;
        Rifle->SetVisibility(bEquipped);
        Magazine->SetVisibility(bEquipped);
    }
    for (int32 I=0;I<Zones.Num();++I)
    {
        auto* Zone=Zones[I].Get();
        const auto Mode=Health>0 ? ECollisionEnabled::QueryOnly : ECollisionEnabled::NoCollision;
        if (Zone->GetCollisionEnabled()!=Mode) Zone->SetCollisionEnabled(Mode);
        if (Health<=0) continue;
        const FVector Start=Point(7+I*2), End=Point(8+I*2);
        const float Radius=HarborBot::Radii[I];
        Zone->SetCapsuleSize(Radius,Radius+.5f*FVector::Distance(Start,End),false);
        Zone->SetRelativeLocationAndRotation((Start+End)*.5,FRotationMatrix::MakeFromZ(End-Start).Rotator());
    }
}

int32 AHarborEnemy::Damage(float DistanceCm, int32 Zone) const
{
    if (DistanceCm>RangeCm || Curve.IsEmpty()) return 0;
    float Value=Curve.Last().Y;
    for (int32 I=1; I<Curve.Num(); ++I)
    {
        const FVector2D L=Curve[I-1],R=Curve[I];
        if (DistanceCm>R.X) continue;
        Value=FMath::Lerp(L.Y,R.Y,(DistanceCm-L.X)/(R.X-L.X));
        break;
    }
    return FMath::RoundToInt(Value*Multipliers[Zone]);
}

void AHarborEnemy::SwitchAction(uint8 Next,double Now,bool Restart)
{
    if (Action!=Next || Restart)
    {
        Action=Next;
        ActionTime=Now;
        ForceNetUpdate();
    }
}

bool AHarborEnemy::ReceiveShot(AFracturedCharacter* Shooter,const FHitResult& Hit)
{
    if (!HasAuthority() || !IsValid(Shooter) || Shooter->Health<=0 || Health<=0 || Hit.GetActor()!=this) return false;
    const int32 Index=Zones.IndexOfByPredicate([&](const TObjectPtr<UCapsuleComponent>& Zone){return Zone.Get()==Hit.GetComponent();});
    if (Index==INDEX_NONE) return false;
    const int32 Part=HarborBot::Parts[Index];
    const int32 Amount=Damage(FVector::Distance(Hit.TraceStart,Hit.ImpactPoint),Part);
    if (!Amount) return false;
    bShieldSlow=Shield>0;
    SlowLeft=FracturedCombat::SlowSeconds;
    FracturedCombat::Absorb(Amount,Health,Shield);
    if (bShieldSlow) MulticastSound(Shield>0?FName(TEXT("shield_hit")):FName(TEXT("shield_break")));
    if (Health<=0)
    {
        SwitchAction(HarborBot::Down,Clock());
        for (auto& Zone : Zones) Zone->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    }
    ForceNetUpdate();
    return Part==1;
}

void AHarborEnemy::MulticastSound_Implementation(FName Cue)
{
    if (GetNetMode()!=NM_DedicatedServer) HarborAudio::Play(this,*Cue.ToString(),GetActorLocation());
}

bool AHarborEnemy::Sees(AFracturedCharacter* Player) const
{
    if (!IsValid(Player) || Player->Health<=0) return false;
    const FVector Eye=GetActorLocation()+FVector(0,0,155);
    const FVector Goal=Player->GetActorLocation()+FVector(0,0,24);
    if (FVector::DistSquared(Eye,Goal)>RangeCm*RangeCm) return false;
    FCollisionQueryParams Params(SCENE_QUERY_STAT(EnemySight),true,this);
    Params.AddIgnoredActor(Player);
    return !GetWorld()->LineTraceTestByChannel(Eye,Goal,ECC_Visibility,Params);
}

void AHarborEnemy::Strafe(float Dt)
{
    const FVector Start=GetActorLocation();
    const float Speed=145.f*(1-FracturedCombat::Slow(SlowLeft,bShieldSlow));
    const FVector End=Start+FVector(0,PatrolSide*Speed*Dt,0);
    const FVector Lift(0,0,92);
    FCollisionQueryParams Params(SCENE_QUERY_STAT(EnemyWalk),false,this);
    if (FMath::Abs(End.Y-Origin.Y)>150 ||
        GetWorld()->SweepTestByChannel(Start+Lift,End+Lift,FQuat::Identity,ECC_Visibility,
            FCollisionShape::MakeCapsule(31,88),Params))
    {
        PatrolSide=-PatrolSide;
        return;
    }
    SetActorLocation(End);
}

void AHarborEnemy::Think(double Now,float Dt)
{
    using namespace HarborBot;
    if (Health<=0)
    {
        if (Now-ActionTime<FracturedCombat::RespawnSeconds) return;
        Health=FracturedCombat::FullHealth;
        Shield=FracturedCombat::FullShield;
        SlowLeft=0;
        Rounds=Capacity;
        Burst=0;
        Target.Reset();
        NextSearch=Now+.5;
        SetActorLocationAndRotation(Origin,SpawnHeading);
        SwitchAction(Idle,Now);
        return;
    }
    SlowLeft=FMath::Max(0.f,SlowLeft-Dt);
    if (Action==Reload)
    {
        if (Now-ActionTime<ReloadSeconds) return;
        Rounds=Capacity;
        Burst=0;
        NextShot=Now+.45;
        SwitchAction(Aim,Now);
    }
    if (Rounds<=0)
    {
        if (Now>=NextShot)
        {
            SwitchAction(Reload,Now);
            MulticastSound(TEXT("reload"));
        }
        return;
    }
    if (Now>=NextSearch)
    {
        NextSearch=Now+.12;
        AFracturedCharacter* Best=nullptr;
        double Distance=TNumericLimits<double>::Max();
        for (TActorIterator<AFracturedCharacter> It(GetWorld()); It; ++It)
        {
            double D=FVector::DistSquared(GetActorLocation(),It->GetActorLocation());
            if (D<Distance && Sees(*It)) { Best=*It; Distance=D; }
        }
        if (Best!=Target.Get())
        {
            Target=Best;
            Burst=0;
            NextShot=Now+.8;
            SwitchAction(Best?Aim:Idle,Now);
        }
    }
    AFracturedCharacter* Player=Target.Get();
    if (!Sees(Player))
    {
        Target.Reset();
        const bool Moving=FMath::Fmod(Now,4.)<3.;
        SwitchAction(Moving?Walk:Idle,Now);
        if (Moving) Strafe(Dt);
        return;
    }
    const FVector Goal=Player->GetActorLocation()+FVector(0,0,28);
    SetActorRotation(FRotator(0,(Goal-GetActorLocation()).Rotation().Yaw,0));
    if (Now<NextShot)
    {
        if (Burst==0 && NextShot-Now>.4 && (Action==Walk || (Action==Fire && Now-ActionTime>.18)))
        {
            SwitchAction(Walk,Now);
            Strafe(Dt);
        }
        else if (Action==Walk) SwitchAction(Aim,Now);
        return;
    }
    --Rounds;
    ++Burst;
    if (Burst>=4) Burst=0;
    NextShot=Now+(Burst==0?.93:Interval);
    SwitchAction(Fire,Now,true);
    MulticastSound(TEXT("shot_vesper_1"));

    // Trace from the chest as well as the eyes so low cover can stop a shot.
    // The pawn capsule need not block Visibility, so test spread against its
    // torso, then check the world along the actual shot segment.
    const FVector From=GetActorLocation()+FVector(0,0,139);
    const float Dist=FVector::Distance(From,Goal);
    const float Spread=FMath::Clamp(Dist*.046f,25.f,125.f);
    const float Side=FMath::FRandRange(-Spread,Spread);
    const float Rise=FMath::FRandRange(-Spread,Spread);
    const FVector End=Goal+GetActorRightVector()*Side+FVector(0,0,Rise);
    FCollisionQueryParams Params(SCENE_QUERY_STAT(EnemyShot),true,this);
    Params.AddIgnoredActor(Player);
    if (FMath::Abs(Side)<32 && FMath::Abs(Rise)<42 &&
        !GetWorld()->LineTraceTestByChannel(From,End,ECC_Visibility,Params))
        Player->ReceiveBotHit(Damage(Dist,0));
}

void AHarborEnemy::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);
    const double Now=Clock();
    if (HasAuthority()) Think(Now,DeltaSeconds);
    UpdatePose(Now);
}
