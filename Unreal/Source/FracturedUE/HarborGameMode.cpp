#include "HarborGameMode.h"
#include "BakedMesh.h"
#include "FracturedCharacter.h"
#include "HarborEnemy.h"
#include "Components/BoxComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/PlayerStart.h"
#include "HAL/PlatformMisc.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "TimerManager.h"

AHarborGameState::AHarborGameState()
{
    SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Origin")));
    WorldGeometry=CreateDefaultSubobject<UBakedMesh>(TEXT("NeoHarbor"));
    WorldGeometry->SetupAttachment(GetRootComponent());
    Background=CreateDefaultSubobject<UBakedMesh>(TEXT("Offshore"));
    Background->SetupAttachment(GetRootComponent());
    Background->SetCastShadow(false);
    const FVector Extents[]={FVector(25,2060,520),FVector(1660,25,520)};
    for(int32 I=0;I<4;++I)
    {
        auto* Wall=CreateDefaultSubobject<UBoxComponent>(*FString::Printf(TEXT("Perimeter%d"),I));
        Wall->SetupAttachment(GetRootComponent());
        Wall->InitBoxExtent(Extents[I/2]);
        const float Sign=I%2?1.f:-1.f;
        Wall->SetRelativeLocation(I<2?FVector(1625*Sign,0,400):FVector(0,2025*Sign,400));
        Wall->SetCollisionProfileName(TEXT("BlockAll"));
    }
    auto* Sun=CreateDefaultSubobject<UDirectionalLightComponent>(TEXT("Sun"));
    Sun->SetupAttachment(GetRootComponent());
    Sun->SetMobility(EComponentMobility::Movable);
    Sun->SetRelativeRotation(FRotator(-52,32,0));
    Sun->SetIntensity(4.5f);
    Sun->SetLightColor(FLinearColor(1.f,.92f,.8f));
    auto* Sky=CreateDefaultSubobject<UExponentialHeightFogComponent>(TEXT("MarineHaze"));
    Sky->SetupAttachment(GetRootComponent());
    Sky->SetFogDensity(.018f);
    Sky->SetStartDistance(1600.f);
}

void AHarborGameState::BeginPlay()
{
    Super::BeginPlay();
    SetActorHiddenInGame(false);
    SetActorEnableCollision(true);
    bLoaded=WorldGeometry->LoadMesh(TEXT("Map/World"),true) &&
        (GetNetMode()==NM_DedicatedServer || Background->LoadMesh(TEXT("Map/Backdrop")));
    if(!bLoaded) UE_LOG(LogTemp,Error,TEXT("Missing Neo Harbor data or M_Harbor. Run prepare and material import."));
}

AHarborGameMode::AHarborGameMode()
{
    DefaultPawnClass=AFracturedCharacter::StaticClass();
    GameStateClass=AHarborGameState::StaticClass();
    HUDClass=AHarborHUD::StaticClass();
}

AActor* AHarborGameMode::ChoosePlayerStart_Implementation(AController* Player)
{
    static const float Lanes[]={0,-120,120,-240,240,360};
    const int32 Slot=Starts++%UE_ARRAY_COUNT(Lanes);
    return GetWorld()->SpawnActor<APlayerStart>(FVector(-900,Lanes[Slot],100),FRotator::ZeroRotator);
}

void AHarborGameMode::StartPlay()
{
    Super::StartPlay();
    GetWorld()->SpawnActor<AHarborEnemy>(FVector(140,0,2),FRotator(0,180,0));
    if(FParse::Param(FCommandLine::Get(),TEXT("FracturedSmoke")))
    {
        FTimerHandle Timer;
        GetWorldTimerManager().SetTimer(Timer,this,&AHarborGameMode::VerifyScene,5.f,false);
    }
}

void AHarborGameMode::VerifyScene()
{
    auto* State=GetGameState<AHarborGameState>();
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Pawn=PC?Cast<AFracturedCharacter>(PC->GetPawn()):nullptr;
    TActorIterator<AHarborEnemy> Enemy(GetWorld());
    auto Ready=[](AActor* Actor,int32 Required)
    {
        TInlineComponentArray<UBakedMesh*> Parts(Actor);
        if(Parts.Num()<Required) return false;
        for(auto* Part:Parts) if(!Part->Ready()) return false;
        return true;
    };
    if(State && State->bLoaded && Pawn && Pawn->GetActorLocation().Z>50 &&
       Ready(Pawn,11) && Enemy && Ready(*Enemy,4) && Cast<AHarborHUD>(PC->GetHUD()))
    {
        UE_LOG(LogTemp,Display,TEXT("FRACTURED_UE_SMOKE_OK"));
    }
    else
    {
        UE_LOG(LogTemp,Error,TEXT("FRACTURED_UE_SMOKE_FAILED"));
    }
    FPlatformMisc::RequestExit(false);
}

void AHarborHUD::DrawHUD()
{
    Super::DrawHUD();
    auto* P=Cast<AFracturedCharacter>(GetOwningPawn());
    if(!Canvas || !P) return;
    const float W=Canvas->SizeX,H=Canvas->SizeY,S=FMath::Min(W/1280.f,H/720.f);
    const FLinearColor Ink(.008f,.025f,.045f,.9f),Mint(.1f,1.f,.72f),Orange(1.f,.25f,.035f),White(1,1,1);
    const float Now=GetWorld()->GetTimeSeconds();
    auto Label=[&](const FString& Text,float X,float Y,float Size,FLinearColor Color)
    {
        DrawText(Text,Color,X,Y,nullptr,S*Size,false);
    };
    DrawRect(Ink,28*S,24*S,305*S,42*S);
    DrawRect(Mint,28*S,24*S,4*S,42*S);
    Label(TEXT("NEO HARBOR    /    UE 0.1.0"),43*S,34*S,1.26f,Mint);
    DrawRect(Ink,28*S,H-101*S,276*S,73*S);
    Label(FString::Printf(TEXT("VEX    %d LP     +%d SCHILD"),P->Health,P->Shield),43*S,H-91*S,1.32f,Now<P->HurtUntil?Orange:White);
    DrawRect(Mint,43*S,H-55*S,245*S*P->Health/200,7*S);
    DrawRect(FLinearColor(.15f,.6f,1),43*S,H-44*S,245*S*P->Shield/50,4*S);
    DrawRect(Ink,W-300*S,H-101*S,272*S,73*S);
    Label(FString::Printf(TEXT("VESPER 72     %02d / %02d"),P->Ammo,P->Reserve),W-284*S,H-91*S,1.5f,P->Ammo<=5?Orange:White);
    Label(P->ReloadAlpha>=0?TEXT("NACHLADEN"):P->bBurstMode?TEXT("B    /    3ER-SALVE"):TEXT("B    /    AUTO"),W-284*S,H-58*S,1.07f,Mint);
    if(P->ReloadAlpha>=0) DrawRect(Mint,W-300*S,H-32*S,272*S*P->ReloadAlpha,4*S);
    if(P->Health<=0)
    {
        Label(TEXT("WIEDEREINSTIEG ..."),W*.5f-100*S,H*.5f,1.5f,Orange);
        return;
    }
    const float Gap=FMath::Clamp(4+P->SpreadDegrees*4,4.f,35.f)*S;
    for(int32 I:{-1,1})
    {
        if(P->AimAlpha<.95f)
        {
            DrawRect(White,W/2+I*Gap-3*S,H/2-S,6*S,2*S);
            DrawRect(White,W/2-S,H/2+I*Gap-3*S,2*S,6*S);
        }
        if(Now<P->HitUntil) DrawLine(W/2-9*S,H/2-I*9*S,W/2+9*S,H/2+I*9*S,P->bHeadshot?Orange:White,2*S);
    }
    DrawRect(Mint,W/2-1.5f*S,H/2-1.5f*S,3*S,3*S);
}
