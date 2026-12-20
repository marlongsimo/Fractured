#include "Harbor.h"
#include "CoreBreak.h"
#include "Crew.h"
#include "Camera/CameraActor.h"
#include "Camera/CameraComponent.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Animation/AnimSequence.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "HAL/PlatformTime.h"

bool ATideHUD::ShowHeroes(float Scale){
 auto* PC=GetOwningPlayerController();
 auto* Match=ACoreBreak::Get(GetWorld());
 auto* W=Cast<ACrewWalker>(GetOwningPawn());
 if(!PC||!Match||!W||!Canvas)return false;
 const bool Toggle=PC->WasInputKeyJustPressed(EKeys::J)||(Match->Phase!=ECorePhase::Menu&&!Match->Shop&&PC->WasInputKeyJustPressed(EKeys::Gamepad_DPad_Down));
 if(PreviewCamera&&(Toggle||PC->WasInputKeyJustPressed(EKeys::Escape))){
  PC->SetViewTarget(W);
  PreviewCamera->Destroy();
  PreviewCamera=nullptr;PreviewBody=nullptr;PreviewClip=nullptr;
  Match->Paused=false;
  UGameplayStatics::SetGamePaused(this,false);
  return true;
 }
 if(!PreviewCamera&&(!Toggle||Match->Paused||OptionsOpen||W->HP<=0))return false;
 const double Now=FPlatformTime::Seconds();
 bool ChangeMesh=false;
 if(!PreviewCamera){
  PreviewCamera=GetWorld()->SpawnActor<ACameraActor>(FVector(0,0,18000),FRotator::ZeroRotator);
  if(!PreviewCamera)return false;
  PreviewCamera->GetCameraComponent()->SetFieldOfView(67.f);
  PreviewCamera->GetCameraComponent()->bConstrainAspectRatio=false;
  PreviewBody=NewObject<USkeletalMeshComponent>(PreviewCamera.Get());
  PreviewBody->SetupAttachment(PreviewCamera->GetRootComponent());
  PreviewBody->SetRelativeLocation(FVector(380,0,-94));
  PreviewBody->SetCollisionEnabled(ECollisionEnabled::NoCollision);
  PreviewBody->RegisterComponent();
  PreviewBody->SetComponentTickEnabled(false);
  auto* Light=NewObject<UPointLightComponent>(PreviewCamera.Get());
  Light->SetupAttachment(PreviewCamera->GetRootComponent());
  Light->SetRelativeLocation(FVector(135,-95,120));
  Light->SetIntensity(3000);Light->SetAttenuationRadius(650);Light->RegisterComponent();
  PC->SetViewTarget(PreviewCamera);
  Match->Paused=true;UGameplayStatics::SetGamePaused(this,true);
  PreviewHero=Match->Phase==ECorePhase::Menu?FrontHero:W->Hero;
  LastDisplay=Now;ChangeMesh=true;
 }
 const TCHAR* Names[]={TEXT("Vex"),TEXT("Lyra"),TEXT("Pulse")};
 struct FEntry{int32 Index;const TCHAR* Name;};
 static const FEntry Table[]={
#include "BodyClips.inl"
 };
 auto Press=[PC](FKey Key){return PC->WasInputKeyJustPressed(Key);};
 if(Press(EKeys::H)||Press(EKeys::Gamepad_FaceButton_Top)){PreviewHero=(PreviewHero+1)%3;ChangeMesh=true;}
 TArray<FString> Clips;
 for(auto& Row:Table)if(Row.Index==PreviewHero)Clips.Add(Row.Name);
 FString Base=FString(TEXT("/Game/Tide/Crew/"))+Names[PreviewHero]+TEXT("/");
 if(ChangeMesh){
  FString Name=FString(TEXT("SK_"))+Names[PreviewHero]+TEXT("_Body");
  PreviewBody->EmptyOverrideMaterials();
  PreviewBody->SetSkeletalMesh(LoadObject<USkeletalMesh>(nullptr,*(Base+Name+TEXT(".")+Name)));
  PreviewIndex=FMath::Max(0,Clips.IndexOfByKey(FString(TEXT("Idle"))));
  PreviewYaw=180;
  const FVector Right=PreviewBody->GetSocketLocation(TEXT("RightUpperArm"))-PreviewBody->GetSocketLocation(TEXT("LeftUpperArm"));
  PreviewYaw+=90-Right.Rotation().Yaw+PreviewBody->GetRelativeRotation().Yaw;
 }
 bool Tint=Press(EKeys::G)||Press(EKeys::Gamepad_FaceButton_Left);
 if(Tint)PreviewOrange=!PreviewOrange;
 if(Tint||ChangeMesh)PreviewBody->SetVectorParameterValueOnMaterials(TEXT("TeamTint"),PreviewOrange?FVector(1,.24,.035):FVector(.045,.94,.9));
 int JumpBy=int(Press(EKeys::Right)||Press(EKeys::Gamepad_DPad_Right))-int(Press(EKeys::Left)||Press(EKeys::Gamepad_DPad_Left));
 if(ChangeMesh||JumpBy){
  PreviewIndex=(PreviewIndex+JumpBy+Clips.Num())%Clips.Num();
  const FString& Name=Clips[PreviewIndex];
  PreviewClip=LoadObject<UAnimSequence>(nullptr,*(Base+TEXT("Body/")+Name+TEXT(".")+Name));
  if(PreviewClip)PreviewBody->PlayAnimation(PreviewClip,false);
  PreviewStart=Now;
 }
 if(PreviewClip){
  float Seconds=FMath::Max(.01f,PreviewClip->GetPlayLength());
  PreviewBody->SetPosition(FMath::Fmod(float(Now-PreviewStart),Seconds),false);
  PreviewBody->TickAnimation(0.f,false);PreviewBody->RefreshBoneTransforms();
 }
 float Turn=int(PC->IsInputKeyDown(EKeys::D))-int(PC->IsInputKeyDown(EKeys::A))+PC->GetInputAnalogKeyState(EKeys::Gamepad_RightX);
 PreviewYaw+=Turn*110*FMath::Min(.08,Now-LastDisplay);LastDisplay=Now;
 PreviewBody->SetRelativeRotation(FRotator(0,PreviewYaw,0));
 DrawRect(FLinearColor(.01,.02,.04,.96),0,0,Canvas->SizeX,67*Scale);
 DrawText(FString::Printf(TEXT("FRACTURED    /    %s    /    %02d    %s"),Names[PreviewHero],PreviewIndex+1,*Clips[PreviewIndex]),FLinearColor::White,30*Scale,19*Scale,nullptr,1.9f*Scale);
 DrawRect(FLinearColor(.01,.02,.04,.96),0,Canvas->SizeY-57*Scale,Canvas->SizeX,57*Scale);
 DrawText(TEXT("A/D  Drehen       Pfeile  Clip       H  Held       G  Teamfarbe       J  Schließen"),FLinearColor(.12,1,.75),30*Scale,Canvas->SizeY-39*Scale,nullptr,1.4f*Scale);
 return true;
}
