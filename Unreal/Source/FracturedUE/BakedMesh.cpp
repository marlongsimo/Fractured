#include "BakedMesh.h"
#include "Materials/MaterialInterface.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Serialization/MemoryReader.h"

UBakedMesh::UBakedMesh()
{
    SetCollisionEnabled(ECollisionEnabled::NoCollision);
    SetGenerateOverlapEvents(false);
    SetCanEverAffectNavigation(false);
    bUseComplexAsSimpleCollision=true;
}

bool UBakedMesh::LoadMesh(const FString& Name,bool bSolid)
{
    const FString File=FPaths::ProjectContentDir()/TEXT("Baked")/(Name+TEXT(".fhm"));
    TArray<uint8> Data;
    if(!FFileHelper::LoadFileToArray(Data,*File) || Data.Num()<16 ||
       FMemory::Memcmp(Data.GetData(),"FHM1",4)!=0) return false;
    FMemoryReader Reader(Data);
    Reader.Seek(4);
    int32 N=0,I=0,F=0;
    Reader<<N<<I<<F;
    static_assert(sizeof(FVector3f)==12,"Cache uses packed float32 triples");
    if(N<3 || N>1000000 || I<3 || I%3 || F<1 || F>512 ||
       16LL+4LL*I+3LL*N+12LL*N*F!=Data.Num()) return false;
    Indices.SetNumUninitialized(I);
    Reader.Serialize(Indices.GetData(),4LL*I);
    for(int32 Index:Indices) if(Index<0 || Index>=N) return false;
    Colors.SetNumUninitialized(N);
    for(auto& Color:Colors)
    {
        uint8 R=0,G=0,B=0;
        Reader<<R<<G<<B;
        Color=FLinearColor::FromSRGBColor(FColor(R,G,B,255)).ToFColor(false);
    }
    Samples.SetNumUninitialized(F*N);
    Reader.Serialize(Samples.GetData(),12LL*F*N);
    if(Reader.IsError()) return false;
    UMaterialInterface* Surface=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Prototype/M_Harbor.M_Harbor"));
    if(!Surface) return false;
    FrameCount=F;
    Points.SetNumUninitialized(N);
    Normals.SetNumUninitialized(N);
    Sample(0);
    SetMaterial(0,Surface);
    if(bSolid)
    {
        SetCollisionProfileName(TEXT("BlockAll"));
        SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);
    }
    CreateMeshSection(0,Points,Indices,Normals,TArray<FVector2D>(),Colors,TArray<FProcMeshTangent>(),bSolid);
    return true;
}

void UBakedMesh::Sample(float Frame)
{
    const int32 N=Points.Num(), A=FMath::FloorToInt(Frame), B=FMath::Min(A+1,FrameCount-1);
    LastFrame=Frame;
    for(int32 Id=0;Id<N;++Id)
    {
        Points[Id]=FVector(FMath::Lerp(Samples[A*N+Id],Samples[B*N+Id],Frame-A));
        Normals[Id]=FVector::ZeroVector;
    }
    for(int32 Id=0;Id<Indices.Num();Id+=3)
    {
        const int32 P=Indices[Id],Q=Indices[Id+1],R=Indices[Id+2];
        const FVector Normal=FVector::CrossProduct(Points[R]-Points[P],Points[Q]-Points[P]);
        Normals[P]+=Normal;
        Normals[Q]+=Normal;
        Normals[R]+=Normal;
    }
    for(auto& Normal:Normals) if(!Normal.Normalize()) Normal=FVector::UpVector;
}

void UBakedMesh::Pose(float Frame)
{
    if(FrameCount<=1) return;
    Frame=FMath::Clamp(Frame,0.f,float(FrameCount-1));
    if(FMath::IsNearlyEqual(LastFrame,Frame)) return;
    Sample(Frame);
    UpdateMeshSection(0,Points,Normals,TArray<FVector2D>(),Colors,TArray<FProcMeshTangent>());
}
