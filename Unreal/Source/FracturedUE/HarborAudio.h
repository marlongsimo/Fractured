#pragma once
#include "CoreMinimal.h"

namespace HarborAudio
{
    void Play(const UObject* Context,const TCHAR* Cue,const FVector& Location,float Volume=.48f);
}
