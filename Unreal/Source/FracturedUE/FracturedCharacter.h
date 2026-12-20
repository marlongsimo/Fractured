#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "CombatRules.h"
#include "FracturedCharacter.generated.h"

class UCameraComponent;

UCLASS()
class FRACTUREDUE_API AFracturedCharacter : public ACharacter
{
    GENERATED_BODY()

public:
    AFracturedCharacter();
    virtual void Tick(float DeltaSeconds) override;
    virtual void SetupPlayerInputComponent(UInputComponent* Input) override;
    virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;

    UPROPERTY(VisibleAnywhere) UCameraComponent* Camera;
    UPROPERTY(ReplicatedUsing=OnRep_Health) int32 Health = 200;
    UPROPERTY(Replicated) int32 Shield = 50;
    UPROPERTY(Replicated) int32 Ammo = 24;
    UPROPERTY(Replicated) int32 Reserve = 72;
    UPROPERTY(Replicated) bool bBurstMode = false;
    float AimAlpha = 0.f;
    float ReloadAlpha = -1.f;
    float Kick = 0.f;
    float HitUntil = 0.f;
    float HurtUntil = 0.f;
    bool bHeadshot = false;
    uint32 ShotCounter = 0;
    float SpreadDegrees = 1.65f;

    void ReceiveBotHit(int32 Amount);

protected:
    virtual void BeginPlay() override;

private:
    UPROPERTY(Replicated) bool bWantsAim = false;
    UPROPERTY(Replicated) bool bWantsSprint = false;
    UPROPERTY(ReplicatedUsing=OnRep_Reload) double ReloadFinish = 0;
    UPROPERTY(Replicated) double SlowFinish = 0;
    UPROPERTY(Replicated) bool bShieldSlow = false;

    FracturedCombat::FVesper Weapon;
    FVector SpawnLocation;
    FRotator SpawnRotation;
    float StepTravel = 0.f;
    bool bAirborneLastTick = false;
    float AimBlend = 0.f;
    double RespawnAt = 0;
    double ServerClock() const;
    void AdvanceWeapon(double Now);
    void UpdateSpeed(double Now);
    void Respawn();
    void MoveForward(float Value);
    void MoveRight(float Value);
    void Turn(float Value);
    void LookUp(float Value);
    void PressJump();
    void ReleaseJump();
    void PressCrouch();
    void ReleaseCrouch();
    void PressAim();
    void ReleaseAim();
    void PressSprint();
    void ReleaseSprint();
    void PressFire();
    void ReleaseFire();
    void PressReload();
    void ToggleFireMode();

    UFUNCTION() void OnRep_Health();
    UFUNCTION() void OnRep_Reload();
    UFUNCTION(Server, Reliable) void ServerStance(bool Aim, bool Sprint);
    UFUNCTION(Server, Reliable) void ServerTrigger(bool Down);
    UFUNCTION(Server, Reliable) void ServerReload();
    UFUNCTION(Server, Reliable) void ServerToggleMode();
    UFUNCTION(NetMulticast, Unreliable) void MulticastShot(float Pitch, float Yaw, float Bloom);
    UFUNCTION(Client, Unreliable) void ClientHit(bool Head);
    UFUNCTION(Client, Unreliable) void ClientHurt(bool Absorbed, bool Broken);
};
