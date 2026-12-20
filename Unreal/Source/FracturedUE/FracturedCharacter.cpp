#include "FracturedCharacter.h"

#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "Components/InputComponent.h"
#include "Engine/World.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/Controller.h"
#include "GameFramework/GameStateBase.h"
#include "InputCoreTypes.h"
#include "Net/UnrealNetwork.h"
#include "HarborAudio.h"
#include "HarborEnemy.h"
#include "VesperView.h"

namespace FC = FracturedCombat;

AFracturedCharacter::AFracturedCharacter()
{
    PrimaryActorTick.bCanEverTick = true;
    bReplicates = true;
    SetReplicateMovement(true);
    bUseControllerRotationYaw = true;
    GetCapsuleComponent()->InitCapsuleSize(34.f, 96.f);
    BaseEyeHeight = 59.f;
    CrouchedEyeHeight = 35.f;
    auto* Move = GetCharacterMovement();
    Move->GetNavAgentPropertiesRef().bCanCrouch = true;
    Move->SetCrouchedHalfHeight(59.f);
    Move->bOrientRotationToMovement = false;
    Move->MaxWalkSpeed = FC::Speed(false, false, false, 0.f);
    Move->MaxWalkSpeedCrouched = FC::Speed(false, false, true, 0.f);
    Move->JumpZVelocity = 700.f;
    Move->GravityScale = 2.24f;
    Move->AirControl = .35f;
    Move->MaxAcceleration = 3500.f;
    Move->BrakingDecelerationWalking = 3200.f;
    Camera = CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));
    Camera->SetupAttachment(GetCapsuleComponent());
    Camera->SetRelativeLocation(FVector(0, 0, BaseEyeHeight));
    Camera->SetFieldOfView(96.f);
    // Control rotation is combined with kick explicitly, never fed back into input.
    Camera->bUsePawnControlRotation = false;
    CreateDefaultSubobject<UVesperView>(TEXT("VesperView"))->SetupAttachment(Camera);
}

void AFracturedCharacter::BeginPlay()
{
    Super::BeginPlay();
    SpawnLocation = GetActorLocation();
    SpawnRotation = GetActorRotation();
}

void AFracturedCharacter::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const
{
    Super::GetLifetimeReplicatedProps(OutLifetimeProps);
    DOREPLIFETIME(AFracturedCharacter, Health);
    DOREPLIFETIME(AFracturedCharacter, Shield);
    DOREPLIFETIME(AFracturedCharacter, Ammo);
    DOREPLIFETIME(AFracturedCharacter, Reserve);
    DOREPLIFETIME(AFracturedCharacter, bBurstMode);
    DOREPLIFETIME(AFracturedCharacter, ReloadFinish);
    DOREPLIFETIME(AFracturedCharacter, SlowFinish);
    DOREPLIFETIME(AFracturedCharacter, bShieldSlow);
    DOREPLIFETIME_CONDITION(AFracturedCharacter, bWantsAim, COND_SkipOwner);
    DOREPLIFETIME_CONDITION(AFracturedCharacter, bWantsSprint, COND_SkipOwner);
}

void AFracturedCharacter::SetupPlayerInputComponent(UInputComponent* Input)
{
    Super::SetupPlayerInputComponent(Input);
    using Player = AFracturedCharacter;
    Input->BindAxis("MoveForward", this, &Player::MoveForward);
    Input->BindAxis("MoveRight", this, &Player::MoveRight);
    Input->BindAxis("Turn", this, &Player::Turn);
    Input->BindAxis("LookUp", this, &Player::LookUp);
    Input->BindAction("Jump", IE_Pressed, this, &Player::PressJump);
    Input->BindAction("Jump", IE_Released, this, &Player::ReleaseJump);
    Input->BindAction("Sprint", IE_Pressed, this, &Player::PressSprint);
    Input->BindAction("Sprint", IE_Released, this, &Player::ReleaseSprint);
    Input->BindAction("Crouch", IE_Pressed, this, &Player::PressCrouch);
    Input->BindAction("Crouch", IE_Released, this, &Player::ReleaseCrouch);
    Input->BindAction("Aim", IE_Pressed, this, &Player::PressAim);
    Input->BindAction("Aim", IE_Released, this, &Player::ReleaseAim);
    Input->BindAction("Fire", IE_Pressed, this, &Player::PressFire);
    Input->BindAction("Fire", IE_Released, this, &Player::ReleaseFire);
    Input->BindAction("Reload", IE_Pressed, this, &Player::PressReload);
    Input->BindKey(EKeys::B, IE_Pressed, this, &Player::ToggleFireMode);
}

void AFracturedCharacter::MoveForward(float Value)
{
    if (Health > 0) AddMovementInput(FRotator(0, GetControlRotation().Yaw, 0).Vector(), Value);
}
void AFracturedCharacter::MoveRight(float Value)
{
    if (Health > 0) AddMovementInput(FRotator(0, GetControlRotation().Yaw + 90, 0).Vector(), Value);
}
void AFracturedCharacter::Turn(float Value) { if (Health > 0) AddControllerYawInput(Value * (1.f - .3f * AimAlpha)); }
void AFracturedCharacter::LookUp(float Value) { if (Health > 0) AddControllerPitchInput(Value * (1.f - .3f * AimAlpha)); }
void AFracturedCharacter::PressJump() { if (Health > 0) Jump(); }
void AFracturedCharacter::ReleaseJump() { StopJumping(); }
void AFracturedCharacter::PressCrouch() { if (Health > 0) Crouch(); }
void AFracturedCharacter::ReleaseCrouch() { UnCrouch(); }
void AFracturedCharacter::PressFire() { if (Health > 0) ServerTrigger(true); }
void AFracturedCharacter::ReleaseFire() { ServerTrigger(false); }
void AFracturedCharacter::PressReload() { if (Health > 0) ServerReload(); }
void AFracturedCharacter::ToggleFireMode() { if (Health > 0) ServerToggleMode(); }
void AFracturedCharacter::PressAim()
{
    if (Health <= 0) return;
    bWantsAim = true;
    ServerStance(true, bWantsSprint);
}
void AFracturedCharacter::ReleaseAim()
{
    bWantsAim = false;
    ServerStance(false, bWantsSprint);
}
void AFracturedCharacter::PressSprint()
{
    if (Health <= 0) return;
    bWantsSprint = true;
    ServerStance(bWantsAim, true);
}
void AFracturedCharacter::ReleaseSprint()
{
    bWantsSprint = false;
    ServerStance(bWantsAim, false);
}

void AFracturedCharacter::ServerStance_Implementation(bool Aim, bool Sprint)
{
    bWantsAim = Health > 0 && Aim;
    bWantsSprint = Health > 0 && Sprint;
    UpdateSpeed(ServerClock());
}
void AFracturedCharacter::ServerTrigger_Implementation(bool Down)
{
    Weapon.Trigger(Health > 0 && Down);
}
void AFracturedCharacter::ServerReload_Implementation()
{
    if (Health > 0) Weapon.Reload(ServerClock());
}
void AFracturedCharacter::ServerToggleMode_Implementation()
{
    if (Health <= 0) return;
    Weapon.Toggle();
    bBurstMode = Weapon.Burst;
}

double AFracturedCharacter::ServerClock() const
{
    const auto* State = GetWorld()->GetGameState();
    return State ? State->GetServerWorldTimeSeconds() : GetWorld()->GetTimeSeconds();
}

void AFracturedCharacter::UpdateSpeed(double Now)
{
    const float Penalty = FC::Slow(static_cast<float>(SlowFinish - Now), bShieldSlow);
    auto* Move = GetCharacterMovement();
    Move->MaxWalkSpeed = FC::Speed(bWantsSprint, bWantsAim, false, Penalty);
    Move->MaxWalkSpeedCrouched = FC::Speed(false, false, true, Penalty);
}

void AFracturedCharacter::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);
    const double Now = ServerClock();
    if (Health <= 0)
    {
        if (HasAuthority() && Now >= RespawnAt) Respawn();
        return;
    }
    UpdateSpeed(Now);
    Kick = FMath::Max(0.f, Kick - DeltaSeconds * 10.f);
    if (HasAuthority()) Weapon.Advance(Now, DeltaSeconds);
    else
    {
        FC::FVesper::Recover(Weapon.Pitch, Weapon.Yaw, DeltaSeconds);
        if (Kick <= 0.f) Weapon.Bloom = FMath::Max(0.f, Weapon.Bloom - DeltaSeconds * 10.f);
    }

    const double End = HasAuthority() ? Weapon.ReloadFinish : ReloadFinish;
    ReloadAlpha = End > Now ? FC::Clamp01(1.f - static_cast<float>(End - Now) / FC::ReloadSeconds) : -1.f;
    const bool Aiming = bWantsAim && ReloadAlpha < 0.f;
    AimBlend = FC::Clamp01(AimBlend + (Aiming ? 1.f : -1.f) * DeltaSeconds / FC::AimSeconds);
    AimAlpha = AimBlend * AimBlend * (3.f - 2.f * AimBlend);
    SpreadDegrees = Weapon.Cone(AimAlpha, static_cast<float>(GetVelocity().Size2D()), GetCharacterMovement()->IsFalling());
    if (HasAuthority() && Controller) AdvanceWeapon(Now);
    if (IsLocallyControlled())
    {
        const bool Airborne = GetCharacterMovement()->IsFalling();
        if (Airborne != bAirborneLastTick)
        {
            HarborAudio::Play(this, Airborne ? TEXT("jump") : TEXT("land"), GetActorLocation());
            StepTravel = 0;
        }
        bAirborneLastTick = Airborne;
        if (!Airborne)
        {
            StepTravel += GetVelocity().Size2D() * DeltaSeconds;
            if (StepTravel >= (bIsCrouched ? 120.f : 175.f))
            {
                HarborAudio::Play(this, TEXT("step"), GetActorLocation(), bIsCrouched ? .12f : bWantsSprint && !Aiming ? .76f : .34f);
                StepTravel = 0;
            }
        }
        Camera->SetRelativeLocation(FVector(0, 0, bIsCrouched ? CrouchedEyeHeight : BaseEyeHeight));
        Camera->SetWorldRotation(GetControlRotation() + FRotator(Weapon.Pitch, Weapon.Yaw, 0));
        Camera->SetFieldOfView(FMath::Lerp(96.f, 78.f, AimAlpha));
    }
}

void AFracturedCharacter::AdvanceWeapon(double Now)
{
    if (ReloadFinish != Weapon.ReloadFinish)
    {
        ReloadFinish = Weapon.ReloadFinish;
        Ammo = Weapon.Rounds;
        Reserve = Weapon.Stock;
        OnRep_Reload();
        ForceNetUpdate();
    }
    // Only the server chooses origin, spread, fire cadence and the hit actor.
    const FRotator View = GetControlRotation() + FRotator(Weapon.Pitch, Weapon.Yaw, 0);
    if (!Weapon.Fire(Now, AimAlpha)) return;
    Ammo = Weapon.Rounds;
    ForceNetUpdate();
    MulticastShot(Weapon.Pitch, Weapon.Yaw, Weapon.Bloom);
    const FVector Origin = GetActorLocation() + FVector(0, 0, bIsCrouched ? CrouchedEyeHeight : BaseEyeHeight);
    const FVector Direction = FMath::VRandCone(View.Vector(), FMath::DegreesToRadians(SpreadDegrees));
    FHitResult Hit;
    FCollisionQueryParams Params(SCENE_QUERY_STAT(FracturedVesper), true, this);
    if (!GetWorld()->LineTraceSingleByChannel(Hit, Origin, Origin + Direction * FC::Range, ECC_Visibility, Params)) return;
    if (auto* Enemy = Cast<AHarborEnemy>(Hit.GetActor())) ClientHit(Enemy->ReceiveShot(this, Hit));
}

void AFracturedCharacter::MulticastShot_Implementation(float Pitch, float Yaw, float Bloom)
{
    if (Health <= 0) return;
    ++ShotCounter;
    if (GetNetMode() == NM_DedicatedServer) return;
    Weapon.Pitch = Pitch;
    Weapon.Yaw = Yaw;
    Weapon.Bloom = Bloom;
    Kick = 1.f;
    HarborAudio::Play(this, TEXT("shot_vesper_1"), GetActorLocation());
}

void AFracturedCharacter::OnRep_Reload()
{
    if (GetNetMode() != NM_DedicatedServer && ReloadFinish > ServerClock())
        HarborAudio::Play(this, TEXT("reload"), GetActorLocation());
}

void AFracturedCharacter::ClientHit_Implementation(bool Head)
{
    if (GetNetMode() == NM_DedicatedServer) return;
    HitUntil = GetWorld()->GetTimeSeconds() + .19f;
    bHeadshot = Head;
    HarborAudio::Play(this, Head ? TEXT("crit") : TEXT("ping"), GetActorLocation());
}

void AFracturedCharacter::ClientHurt_Implementation(bool Absorbed, bool Broken)
{
    if (GetNetMode() == NM_DedicatedServer) return;
    HurtUntil = GetWorld()->GetTimeSeconds() + .3f;
    if (Absorbed) HarborAudio::Play(this, Broken ? TEXT("shield_break") : TEXT("shield_hit"), GetActorLocation());
}

void AFracturedCharacter::ReceiveBotHit(int32 Amount)
{
    if (!HasAuthority() || Health <= 0 || Amount <= 0) return;
    const bool Protected = FC::Absorb(Amount, Health, Shield) > 0;
    const double Now = ServerClock();
    bShieldSlow = Protected;
    SlowFinish = Now + FC::SlowSeconds;
    UpdateSpeed(Now);
    ClientHurt(Protected, Protected && Shield == 0);
    if (Health == 0)
    {
        RespawnAt = Now + FC::RespawnSeconds;
        Weapon = FC::FVesper();
        ReloadFinish = 0;
        OnRep_Health();
    }
    ForceNetUpdate();
}

void AFracturedCharacter::OnRep_Health()
{
    SetActorEnableCollision(Health > 0);
    if (Health > 0)
    {
        if (GetCharacterMovement()->MovementMode == MOVE_None)
            GetCharacterMovement()->SetMovementMode(MOVE_Walking);
        return;
    }
    StopJumping();
    UnCrouch();
    bWantsAim = bWantsSprint = false;
    AimAlpha = AimBlend = Kick = HitUntil = 0.f;
    Weapon.Pitch = Weapon.Yaw = Weapon.Bloom = 0.f;
    ReloadAlpha = -1.f;
    GetCharacterMovement()->StopMovementImmediately();
    GetCharacterMovement()->DisableMovement();
}

void AFracturedCharacter::Respawn()
{
    SetActorEnableCollision(true);
    if (!TeleportTo(SpawnLocation, SpawnRotation))
    {
        SetActorEnableCollision(false);
        RespawnAt = ServerClock() + .25;
        return;
    }
    Health = FC::FullHealth;
    Shield = FC::FullShield;
    Ammo = Weapon.Rounds;
    Reserve = Weapon.Stock;
    bBurstMode = Weapon.Burst;
    SlowFinish = 0;
    GetCharacterMovement()->SetMovementMode(MOVE_Walking);
    if (Controller)
    {
        Controller->SetControlRotation(SpawnRotation);
        Controller->ClientSetRotation(SpawnRotation, true);
    }
    ForceNetUpdate();
}
