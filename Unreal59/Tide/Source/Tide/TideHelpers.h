#pragma once
#include "Harbor.h"
namespace TideUtil {
inline FVector Center(const Tide::Item& A){return FVector(A.x,A.y,A.z+A.dz*.5);}
inline FVector Ext(const Tide::Item& A){return FVector(A.dx,A.dy,A.dz);}
inline FString Str(const char* S){return FString(UTF8_TO_TCHAR(S));}
inline FVector Travel(const Tide::Item& A){
 if(A.is("Crane"))return FVector(0,700,0);
 return FVector(0,0,A.is("Bridge")?500:A.is("Gate")?300:154);
}
inline FVector SpawnAt(int Slot){
 const int S=FMath::Clamp(Slot,0,9);
 return FVector(S<5?-4600:4600,200*(S%5-2),98);
}
inline FRotator Facing(int Slot){return FRotator(0,Slot<5?0:180,0);}
}
