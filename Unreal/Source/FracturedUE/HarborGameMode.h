#pragma once
#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/GameStateBase.h"
#include "GameFramework/HUD.h"
#include "HarborGameMode.generated.h"

UCLASS()
class FRACTUREDUE_API AHarborGameState : public AGameStateBase
{
    GENERATED_BODY()
public:
    AHarborGameState();
    virtual void BeginPlay() override;
    bool bLoaded=false;
private:
    UPROPERTY() TObjectPtr<class UBakedMesh> WorldGeometry;
    UPROPERTY() TObjectPtr<class UBakedMesh> Background;
};

UCLASS()
class FRACTUREDUE_API AHarborGameMode : public AGameModeBase
{
    GENERATED_BODY()
public:
    AHarborGameMode();
    virtual AActor* ChoosePlayerStart_Implementation(AController* Player) override;
    virtual void StartPlay() override;
private:
    void VerifyScene();
    int32 Starts=0;
};

UCLASS()
class FRACTUREDUE_API AHarborHUD : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
};
