#include "VesperView.h"
#include "BakedMesh.h"
#include "FracturedCharacter.h"
#include "Camera/CameraComponent.h"
#include "Components/PointLightComponent.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"

UVesperView::UVesperView()
{
    PrimaryComponentTick.bCanEverTick = true;
    PrimaryComponentTick.TickGroup = TG_PostPhysics;
}

UBakedMesh* UVesperView::LoadPart(const FString& Name, USceneComponent* Parent)
{
    UBakedMesh* Part = NewObject<UBakedMesh>(GetOwner());
    Part->SetupAttachment(Parent);
    Part->SetOnlyOwnerSee(true);
    Part->SetCastShadow(false);
    Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Part->RegisterComponent();
    if (!Part->LoadMesh(FString(TEXT("Arms/")) + Name)) return nullptr;
    return Part;
}

bool UVesperView::BuildView()
{
    TArray<FString> Rows;
    const FString Path = FPaths::ProjectContentDir() / TEXT("Baked/Arms/Sockets.csv");
    if (!FFileHelper::LoadFileToStringArray(Rows, *Path) || Rows.Num() != 69) return false;
    for (const FString& Row : Rows)
    {
        TArray<FString> Values;
        if (Row.ParseIntoArray(Values, TEXT(","), false) != 14) return false;
        auto Read = [&Values](int32 Index) { return FCString::Atod(*Values[Index]); };
        auto Pose = [&Read](int32 N)
        {
            FQuat Rotation(Read(N+3), Read(N+4), Read(N+5), Read(N+6));
            Rotation.Normalize();
            return FTransform(Rotation, FVector(Read(N), Read(N+1), Read(N+2)));
        };
        GripTrack.Add(Pose(0));
        MagazineTrack.Add(Pose(7));
    }

    for (const TCHAR* Name : {TEXT("Arms"), TEXT("Cuff_L"), TEXT("Cuff_R"),
                             TEXT("WristLight_L"), TEXT("WristLight_R")})
    {
        UBakedMesh* Part = LoadPart(Name, this);
        if (!Part) return false;
        Arms.Add(Part);
    }
    Rifle = LoadPart(TEXT("Chassis"), this);
    if (!Rifle || !LoadPart(TEXT("Trigger"), Rifle) || !LoadPart(TEXT("Optic"), Rifle)) return false;
    Bolt = LoadPart(TEXT("Bolt"), Rifle);
    Magazine = LoadPart(TEXT("Magazine"), this);
    Flash = LoadPart(TEXT("Flash"), Rifle);
    if (!Bolt || !Magazine || !Flash) return false;
    Flash->SetRelativeLocation(FVector(36.1, 0, 1.5));
    Light = NewObject<UPointLightComponent>(GetOwner());
    Light->SetupAttachment(Flash);
    Light->SetLightColor(FLinearColor(1.f,.46f,.11f));
    Light->SetAttenuationRadius(92.f);
    Light->SetCastShadows(false);
    Light->RegisterComponent();
    return true;
}

FTransform UVesperView::Sample(const TArray<FTransform>& Track, float Frame) const
{
    const int32 Index = FMath::FloorToInt(Frame);
    FTransform Result;
    Result.Blend(Track[Index], Track[FMath::Min(Index+1,Track.Num()-1)], Frame-Index);
    return Result;
}

void UVesperView::TickComponent(float DeltaTime, ELevelTick TickType,
                               FActorComponentTickFunction* ThisTickFunction)
{
    Super::TickComponent(DeltaTime, TickType, ThisTickFunction);
    AFracturedCharacter* Player = Cast<AFracturedCharacter>(GetOwner());
    // On clients possession can arrive several frames after BeginPlay.
    if (!Player || Player->Health <= 0 || !Player->IsLocallyControlled() || Player->GetNetMode() == NM_DedicatedServer)
    {
        if (bReady && IsVisible()) SetVisibility(false, true);
        return;
    }
    if (!bReady)
    {
        bReady = BuildView();
        if (!bReady)
        {
            UE_LOG(LogTemp, Error, TEXT("Vesper view unavailable. Check Content/Baked/Arms."));
            SetVisibility(false,true);
            SetComponentTickEnabled(false);
            return;
        }
    }
    if (!IsVisible()) SetVisibility(true,true);
    const bool bLoading = Player->ReloadAlpha >= 0.f;
    const float Reload = FMath::Clamp(Player->ReloadAlpha, 0.f, 1.f);
    const float Aim = FMath::Clamp(Player->AimAlpha, 0.f, 1.f);
    // If reload was pressed while aiming, lower the sight first and catch
    // up by the extraction key. The release timestamp stays fixed.
    if (!bLoading) bLoweringSight = false;
    else if (Aim > 0.f) bLoweringSight = true;
    constexpr float Lower = FracturedCombat::AimSeconds / FracturedCombat::ReloadSeconds;
    float PoseTime = Reload;
    if (bLoweringSight && Reload < .25f)
        PoseTime = .25f * FMath::Max(0.f, (Reload-Lower)/(.25f-Lower));
    const float Frame = bLoading && Aim <= 0.f ? 8.f+60.f*PoseTime : 7.f*Aim;
    const float Kick = FMath::Clamp(Player->Kick, 0.f, 1.f);
    const float Speed = FMath::Min(1.f, float(Player->GetVelocity().Size2D())/520.f);
    Stride = FMath::Fmod(Stride+DeltaTime*Speed*11.f, 2.f*PI);
    const float Bob = Speed*(1.f-Aim)*(bLoading ? .2f : 1.f);
    // Keep the 45.7-degree vertical reference framing in a 16:9 horizontal-FOV camera.
    // Uniform downscaling reduces wall clipping without changing angular size.
    // Return to uniform scale as the rifle turns, avoiding shear between
    // the animated geometry and the separately mounted rigid components.
    const float Projection = .75f / FMath::Tan(FMath::DegreesToRadians(Player->Camera->FieldOfView*.5f));
    const float Depth = FMath::Lerp(Projection, 1.f, FMath::Sin(PI*PoseTime));
    constexpr float Scale = .44f;
    SetRelativeScale3D(FVector(Depth,1,1)*Scale);
    SetRelativeLocationAndRotation(FVector(-2.6f*Kick, Bob*FMath::Sin(Stride),
        Bob*.8f*FMath::Cos(Stride*2.f))*Scale,
        FRotator((2.8f-1.6f*Aim)*Kick, 0, Kick*.7f));
    for (UBakedMesh* Part : Arms) Part->Pose(Frame);
    Rifle->SetRelativeTransform(Sample(GripTrack, Frame));
    Bolt->SetRelativeLocation(FVector(-3.3f*Kick,0,0));

    // Reuse the same mesh after the empty magazine leaves the view frustum.
    constexpr float Release = .37f;
    constexpr float Pickup = .54f;
    const bool bAirborne = bLoading && Reload >= Release && Reload < Pickup;
    FTransform Mag = Sample(MagazineTrack, bAirborne ? 8.f+60.f*Release : Frame);
    if (bAirborne)
    {
        const float Time = (Reload-Release)*FracturedCombat::ReloadSeconds;
        Mag.AddToTranslation(FVector(52.f*Time, -270.f*Time, 64.f*Time-490.5f*Time*Time));
        Mag.SetRotation(FQuat(FVector(1,.35,-.25).GetSafeNormal(),
            FMath::DegreesToRadians(740.f*Time))*Mag.GetRotation());
    }
    Magazine->SetRelativeTransform(Mag);
    FlashTime = Player->ShotCounter != PreviousShot ? .043f : FMath::Max(0.f,FlashTime-DeltaTime);
    PreviousShot = Player->ShotCounter;
    Flash->SetVisibility(FlashTime>0.f,true);
    Flash->SetRelativeScale3D(FVector(.5f+FlashTime*12.f));
    Light->SetIntensity(FlashTime*1800.f);
}
