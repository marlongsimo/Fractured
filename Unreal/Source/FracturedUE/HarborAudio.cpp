#include "HarborAudio.h"
#include "Components/AudioComponent.h"
#include "Engine/World.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Sound/SoundWaveProcedural.h"
#include "TimerManager.h"

void HarborAudio::Play(const UObject* Context,const TCHAR* Cue,const FVector& Location,float Volume)
{
    UWorld* World=Context->GetWorld();
    if(!World || World->GetNetMode()==NM_DedicatedServer) return;
    static TMap<FString,TArray<uint8>> Cache;
    auto& Bytes=Cache.FindOrAdd(FString(Cue));
    if(Bytes.IsEmpty())
    {
        FString Path=FPaths::ProjectContentDir()/TEXT("Baked/Audio")/(FString(Cue)+TEXT(".pcm"));
        if(!FFileHelper::LoadFileToArray(Bytes,*Path)) return;
    }
    if(Bytes.Num()<=4) return;
    uint32 Rate=0;
    FMemory::Memcpy(&Rate,Bytes.GetData(),4);
    if(Rate<8000 || Rate>96000) return;
    auto* Wave=NewObject<USoundWaveProcedural>();
    Wave->SetSampleRate(Rate);
    Wave->NumChannels=1;
    Wave->Duration=(Bytes.Num()-4)/(2.f*Rate);
    Wave->bLooping=false;
    Wave->QueueAudio(Bytes.GetData()+4,Bytes.Num()-4);
    auto* Player=UGameplayStatics::SpawnSoundAtLocation(World,Wave,Location,FRotator::ZeroRotator,Volume);
    if(Player)
    {
        // Procedural waves can otherwise keep emitting silence after the buffer drains.
        FTimerHandle Stop;
        World->GetTimerManager().SetTimer(Stop,FTimerDelegate::CreateWeakLambda(Player,[Player](){ Player->Stop(); }),
            Wave->Duration+.09f,false);
    }
}
