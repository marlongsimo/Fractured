#include "Harbor.h"
#include "TideHelpers.h"
#include "Engine/StaticMesh.h"
#include "Components/BoxComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/TextRenderComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/SkyAtmosphereComponent.h"
#include "Components/SkyLightComponent.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Materials/Material.h"
#include "Sound/SoundBase.h"
#include "Engine/World.h"
#include "UObject/ConstructorHelpers.h"
using namespace TideUtil;
namespace {
template<class T> T* Make(ATideArena* A){
 T* C=NewObject<T>(A,NAME_None,RF_Transient);
 C->SetupAttachment(A->GetRootComponent());
 C->ComponentTags.Add(TEXT("HarborGenerated"));C->SetMobility(EComponentMobility::Movable);
 return C;
}
FTransform Fit(UStaticMesh* M,FVector P,FVector D,FRotator R,bool Turn=false){
 FVector S=M->GetBounds().BoxExtent*2;
 if(S.X>1.3*S.Y && D.X!=D.Y)Turn=D.X<D.Y;
 else if(S.Y>1.3*S.X && D.X!=D.Y)Turn=D.X>D.Y;
 if(Turn){Swap(D.X,D.Y);R.Yaw+=90;}
 FVector Scale=D/S.ComponentMax(FVector(.01));
 return FTransform(R,P-R.RotateVector(M->GetBounds().Origin*Scale),Scale);
}
}
ATideArena::ATideArena(){
 bReplicates=true;bAlwaysRelevant=true;SetReplicateMovement(false);SetNetUpdateFrequency(25.f);
 PrimaryActorTick.bCanEverTick=true;
 SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Origin")));
 auto* Sun=CreateDefaultSubobject<UDirectionalLightComponent>(TEXT("Sun"));
 Sun->SetupAttachment(RootComponent);Sun->SetMobility(EComponentMobility::Movable);
 Sun->SetRelativeRotation(FRotator(-51,32,0));Sun->SetIntensity(4.5f);Sun->SetAtmosphereSunLight(true);
 auto* Sky=CreateDefaultSubobject<USkyAtmosphereComponent>(TEXT("Atmosphere"));Sky->SetupAttachment(RootComponent);
 auto* Fill=CreateDefaultSubobject<USkyLightComponent>(TEXT("Sky"));
 Fill->SetupAttachment(RootComponent);Fill->SetMobility(EComponentMobility::Movable);Fill->SetIntensity(1.3f);
}
UStaticMesh* ATideArena::Asset(const FString& Key){
 if(auto* V=Library.Find(Key))return V->Get();
 FString Path=TEXT("/Game/Tide/Mesh/")+Key+TEXT(".")+Key;
 UStaticMesh* M=(Key==TEXT("Cube")||Key==TEXT("Sphere"))?nullptr:LoadObject<UStaticMesh>(nullptr,*Path,nullptr,LOAD_NoWarn);
 if(Key==TEXT("Sphere"))M=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
 if(!M)M=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cube.Cube"));
 Library.Add(Key,M);return M;
}
UMaterialInterface* ATideArena::Paint(const FString& Key){
 if(auto* V=Palette.Find(Key))return V->Get();
 UMaterialInterface* M=LoadObject<UMaterialInterface>(nullptr,*(TEXT("/Game/Tide/Materials/M_")+Key+TEXT(".M_")+Key),nullptr,LOAD_NoWarn);
 if(!M){
  static const TMap<FString,FString> Swatch={
   {TEXT("Navy"),TEXT("152A46")},{TEXT("Ice"),TEXT("E5F1EF")},{TEXT("Lagoon"),TEXT("1392AC")},
   {TEXT("Cyan"),TEXT("23E9FA")},{TEXT("Gold"),TEXT("FF8822")},{TEXT("Slate"),TEXT("476782")},
   {TEXT("Ceramic"),TEXT("FFBE69")},{TEXT("Chip"),TEXT("C76931")},{TEXT("Crack"),TEXT("622F27")},
   {TEXT("Glass"),TEXT("7EBFD9")},{TEXT("Harbor"),TEXT("7498AC")},{TEXT("Dark"),TEXT("222735")}};
  auto* Base=LoadObject<UMaterialInterface>(nullptr,TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
  if(!Base)return UMaterial::GetDefaultMaterial(MD_Surface);
  auto* Inst=UMaterialInstanceDynamic::Create(Base,this);
  Inst->SetVectorParameterValue(TEXT("Color"),FLinearColor::FromSRGBColor(FColor::FromHex(Swatch.FindRef(Key))));
  M=Inst;
 }
 Palette.Add(Key,M);return M;
}
void ATideArena::OnConstruction(const FTransform& Transform){
 Super::OnConstruction(Transform);
 if(GetWorld()&&!GetWorld()->IsGameWorld()&&!IsTemplate())RebuildHarbor();
}
void ATideArena::RebuildHarbor(){
 TInlineComponentArray<UActorComponent*> Old;GetComponents(Old);
 for(auto* C:Old)if(C->ComponentHasTag(TEXT("HarborGenerated")))C->DestroyComponent();
 Shards.Reset();Cursor=0;Library.Reset();Palette.Reset();Lookup.Reset();Batches.Reset();Draw.Reset();Dynamic.Reset();Audio.Reset();
 Draw.SetNum(Tide::count);
 for(const TCHAR* Name:{TEXT("Alarm"),TEXT("Crack"),TEXT("GlassHit"),TEXT("Vent"),TEXT("SurgeReport"),TEXT("SurgeRack"),TEXT("SurgeSeat"),TEXT("OrionReport"),TEXT("OrionSeat")}){
  const FString Path=FString(TEXT("/Game/Tide/Audio/"))+Name+TEXT(".")+Name;
  Audio.Add(LoadObject<USoundBase>(nullptr,*Path,nullptr,LOAD_NoWarn));
 }
 auto Place=[&](FString Model,FString Mat,FVector P,FVector D,FRotator R,bool Turn=false){
  FString Key=Model+TEXT("/")+Mat;
  auto*& C=Batches.FindOrAdd(Key);
  auto* M=Asset(Model);
  if(!C){
   C=Make<UInstancedStaticMeshComponent>(this);C->SetStaticMesh(M);
   C->SetCollisionEnabled(ECollisionEnabled::NoCollision);C->SetCanEverAffectNavigation(false);
   C->SetMaterial(0,Paint(Mat));if(M->GetStaticMaterials().Num()>1)C->SetMaterial(1,Paint(TEXT("Lagoon")));
   C->RegisterComponent();
  }
  C->AddInstance(Fit(M,P,D,R,Turn));
 };
 for(int I=0;I<Tide::count;++I){
  const auto& A=Tide::layout[I];if(A.is("Spawn"))continue;
  auto& V=Draw[I];FVector P=Center(A),D=Ext(A);FRotator R=FRotator::ZeroRotator;
  bool Active=A.health()||A.motor();
  if(Active)Dynamic.Add(I);
  if(A.is("Site")||A.is("Sign")){
   if(A.is("Site")){
    for(int J=0;J<40;++J){
     FRotator Yaw(0,9*J,0);Place(TEXT("Cube"),Str(A.model),P+Yaw.Vector()*343,FVector(16,49,4),Yaw);
    }
   }
   for(int Side:{1,-1}){
    if(A.is("Site")&&Side<0)continue;
    auto* Text=Make<UTextRenderComponent>(this);
    Text->SetText(FText::FromString(Str(A.zone)));Text->SetHorizontalAlignment(EHTA_Center);
    Text->SetVerticalAlignment(EVRTA_TextCenter);Text->SetWorldSize(A.is("Site")?250:85);
    Text->SetRelativeLocation(P+FVector(A.is("Site")?0:Side*11,0,A.is("Site")?4:0));
    Text->SetRelativeRotation(FRotator(A.is("Site")?90:0,Side==1?0:180,0));Text->SetCollisionEnabled(ECollisionEnabled::NoCollision);Text->RegisterComponent();
   }
   if(A.is("Site"))continue;
  }
  if(A.is("Up")||A.is("Down")){
   R.Pitch=(A.is("Up")?1:-1)*FMath::RadiansToDegrees(FMath::Atan2(D.Z,D.X));
   D.X=FMath::Sqrt(D.X*D.X+D.Z*D.Z);D.Z=28;
   for(double Sign:{-1.,1.})Place(TEXT("Cube"),TEXT("Gold"),P+FVector(0,Sign*(D.Y/2-16),2),FVector(D.X,14,2),R);
   P-=R.RotateVector(FVector(0,0,14));
  }
  V.Home=P;
  if(!A.is("Art")&&!A.is("Sign")&&!A.is("Panel")){
   V.Box=Make<UBoxComponent>(this);V.Box->SetBoxExtent(D*.5);
   V.Box->SetRelativeLocationAndRotation(P,R);V.Box->SetCollisionProfileName(TEXT("BlockAllDynamic"));
   V.Box->SetGenerateOverlapEvents(false);V.Box->RegisterComponent();Lookup.Add(V.Box,I);
  }
  FString M=Str(A.model);if(M==TEXT("Hidden"))continue;
  bool Detail=M.Contains(TEXT("_"))||M==TEXT("Gantry")||M==TEXT("Sea")||M==TEXT("Freighter")||M==TEXT("Quay");
  FString Mat=Detail?TEXT("Harbor"):M;
  if(!Detail)M=TEXT("Cube");
  if(A.is("Glass"))Mat=TEXT("Glass");
  if(!Active){Place(M,Mat,P,D,R,Detail&&A.turn);continue;}
  if(!A.is("Panel")){
   V.Skin=Make<UStaticMeshComponent>(this);V.Skin->SetStaticMesh(Asset(M));
   V.Skin->SetRelativeTransform(Fit(Asset(M),P,D,R,Detail&&A.turn));
   V.Skin->SetCollisionEnabled(ECollisionEnabled::NoCollision);V.Skin->SetMaterial(0,Paint(Mat));
   V.Skin->RegisterComponent();
  }
  Refresh(I);
 }
}
void ATideArena::Refresh(int32 I){
 auto& V=Draw[I];const auto& A=Tide::layout[I];const auto& S=Rules.states[I];
 if(A.is("Panel")){
  int N=0;
  S.rectangles([&](int X,int Y,int W,int H,int Stage){
   if(N>=V.Rects.Num()){
    auto* C=Make<UStaticMeshComponent>(this);C->SetStaticMesh(Asset(TEXT("Cube")));
    C->SetCollisionProfileName(TEXT("BlockAllDynamic"));C->SetGenerateOverlapEvents(false);
    C->RegisterComponent();V.Rects.Add(C);Lookup.Add(C,I);
   }
   auto* C=V.Rects[N++];double U=(X+W*.5-8)*25,Z=(Y+H*.5-8)*25;
   FVector Size=A.turn?FVector(W*25,26,H*25):FVector(26,W*25,H*25);
   C->SetRelativeTransform(Fit(Asset(TEXT("Cube")),V.Home+(A.turn?FVector(U,0,Z):FVector(0,U,Z)),Size,FRotator::ZeroRotator));
   C->SetMaterial(0,Paint(Stage==2?TEXT("Crack"):Stage==1?TEXT("Chip"):S.armor?TEXT("Ice"):TEXT("Ceramic")));
   C->SetVisibility(true);C->SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);
  });
  for(;N<V.Rects.Num();N++){V.Rects[N]->SetVisibility(false);V.Rects[N]->SetCollisionEnabled(ECollisionEnabled::NoCollision);}
  return;
 }
 if(A.motor()){
  FVector Delta=Travel(A)*S.pos;
  V.Box->SetRelativeLocation(V.Home+Delta);
  auto* M=V.Skin->GetStaticMesh();
  V.Skin->SetRelativeTransform(Fit(M,V.Home+Delta,Ext(A),FRotator::ZeroRotator,A.turn!=0));
  V.Skin->SetMaterial(0,Paint(S.blocked?TEXT("Crack"):S.wait>0?TEXT("Gold"):TEXT("Harbor")));return;
 }
 V.Box->SetCollisionEnabled(S.broken?ECollisionEnabled::NoCollision:ECollisionEnabled::QueryAndPhysics);
 V.Skin->SetVisibility(!S.broken);
 FString Base=A.is("Glass")?TEXT("Glass"):A.is("Pipe")?TEXT("Cyan"):A.is("Fuse")?TEXT("Gold"):TEXT("Harbor");
 V.Skin->SetMaterial(0,Paint(S.damage?TEXT("Chip"):Base));
}
void ATideArena::Debris(int32 Sound,FVector Point){
 for(int N=0;N<(Sound==1?4:12);N++){
  if(Shards.Num()<96){
   auto& S=Shards.AddDefaulted_GetRef();S.Mesh=Make<UStaticMeshComponent>(this);
   S.Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);S.Mesh->SetCastShadow(false);S.Mesh->RegisterComponent();
  }
  auto& S=Shards[Cursor];Cursor=(Cursor+1)%96;S.Vapor=Sound==3;
  S.Point=Point;S.Life=S.Vapor?1.3f:FMath::FRandRange(.2f,.52f);
  S.Velocity=FMath::VRand()*(S.Vapor?42.:155.)+FVector(0,0,S.Vapor?120:165);
  S.Mesh->SetStaticMesh(Asset(S.Vapor?TEXT("Sphere"):TEXT("Cube")));
  S.Mesh->SetMaterial(0,Paint(Sound==1?TEXT("Gold"):Sound==2?TEXT("Cyan"):TEXT("Glass")));
  S.Mesh->SetWorldLocation(S.Point);S.Mesh->SetWorldScale3D(FVector(.025,.05,.015));S.Mesh->SetVisibility(true);
 }
}
void ATideArena::UpdateDebris(float Dt){
 for(auto& S:Shards)if(S.Life>0){
  S.Life-=Dt;
  if(S.Life<=0||InPlan){S.Life=0;S.Mesh->SetVisibility(false);continue;}
  if(S.Vapor)S.Mesh->SetWorldScale3D(FVector(.36*FMath::Sin(2.4*S.Life)));
  else S.Velocity.Z-=980*Dt;
  S.Point+=S.Velocity*Dt;S.Mesh->SetWorldLocationAndRotation(S.Point,FRotator(S.Life*700,S.Life*900,0));
 }
}
