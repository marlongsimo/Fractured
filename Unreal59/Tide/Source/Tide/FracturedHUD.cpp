#include "Harbor.h"
#include "CoreBreak.h"
#include "Crew.h"
#include "Engine/Canvas.h"
#include "Engine/Engine.h"
#include "Engine/Texture2D.h"
#include "Engine/World.h"
#include "GameFramework/GameUserSettings.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "Kismet/KismetSystemLibrary.h"
#include "Misc/ConfigCacheIni.h"
#include <initializer_list>

namespace TideHud {
using Color = FLinearColor;
const Color Ink(.004f,.011f,.023f), Panel(.008f,.022f,.041f,.95f), Tile(.021f,.046f,.075f);
const Color Mint(.10f,.94f,.65f), Red(1,.17f,.16f), Gold(1,.75f,.2f);
const Color White(.94f,.98f,1), Soft(.48f,.64f,.76f), Blue(.22f,.62f,1);
const TCHAR* const Heroes[] = {TEXT("VEX"), TEXT("LYRA"), TEXT("PULSE")};
const TCHAR* const Art[] = {TEXT("HeroVex"), TEXT("HeroLyra"), TEXT("HeroPulse")};
const TCHAR* const Roles[] = {TEXT("ANGRIFF"),TEXT("SUPPORT"),TEXT("AUFKLÄRUNG")};
const TCHAR* const Skills[][2] = {{TEXT("Dash"),TEXT("Selbstheilung")},{TEXT("Heildrohne"),TEXT("Schutzimpuls")},{TEXT("Sensor"),TEXT("Sonde")}};
const TCHAR* const WeaponNames[] = {TEXT("SPARK"), TEXT("RIFT"), TEXT("VESPER 72"), TEXT("SURGE-5"), TEXT("ORION-12")};
const TCHAR* const Categories[] = {TEXT("Pistole"),TEXT("Maschinenpistole"),TEXT("Sturmgewehr"),TEXT("Schrotflinte"),TEXT("Präzisionsgewehr")};
const TCHAR* const DifficultyNames[] = {TEXT("Leicht"),TEXT("Normal"),TEXT("Schwer")};
constexpr const TCHAR* Preferences=TEXT("Fractured.Player");
const TCHAR* const QualityNames[] = {TEXT("Niedrig"),TEXT("Mittel"),TEXT("Hoch")};
}

void ATideHUD::DrawHUD()
{
 Super::DrawHUD();
 using namespace TideHud;
 auto* PC = GetOwningPlayerController();
 auto* C = ACoreBreak::Get(GetWorld());
 auto* W = Cast<ACrewWalker>(GetOwningPawn());
 if (!Canvas || !PC || !W || !C || W->Slot < 0 || W->Slot >= 10 || !GEngine) return;
 auto ApplyQuality=[&]() {
  if (auto* Settings=GEngine->GetGameUserSettings()) {
   Settings->SetOverallScalabilityLevel(C->Quality);
   Settings->ApplyNonResolutionSettings();
  }
 };
 if (LastPage<0 && GConfig) {
  GConfig->GetFloat(Preferences,TEXT("Sensitivity"),C->Sensitivity,GGameUserSettingsIni);
  GConfig->GetFloat(Preferences,TEXT("Volume"),C->Volume,GGameUserSettingsIni);
  GConfig->GetInt(Preferences,TEXT("Difficulty"),C->Difficulty,GGameUserSettingsIni);
  GConfig->GetBool(Preferences,TEXT("LargeReticle"),LargeReticle,GGameUserSettingsIni);
  C->Sensitivity=FMath::Clamp(C->Sensitivity,.1f,4.f);
  C->Volume=FMath::Clamp(C->Volume,0.f,1.f);
  C->Difficulty=FMath::Clamp(C->Difficulty,0,2);
  if (GConfig->GetInt(Preferences,TEXT("Quality"),C->Quality,GGameUserSettingsIni)) {
   C->Quality=FMath::Clamp(C->Quality,0,2);
   ApplyQuality();
  }
 }
 auto SavePreferences=[&]() {
  if (!GConfig) return;
  GConfig->SetFloat(Preferences,TEXT("Sensitivity"),C->Sensitivity,GGameUserSettingsIni);
  GConfig->SetFloat(Preferences,TEXT("Volume"),C->Volume,GGameUserSettingsIni);
  GConfig->SetInt(Preferences,TEXT("Difficulty"),C->Difficulty,GGameUserSettingsIni);
  GConfig->SetInt(Preferences,TEXT("Quality"),C->Quality,GGameUserSettingsIni);
  GConfig->SetBool(Preferences,TEXT("LargeReticle"),LargeReticle,GGameUserSettingsIni);
  GConfig->Flush(false,GGameUserSettingsIni);
 };
 const int S = W->Slot;
 const float Scale = FMath::Min(Canvas->SizeX/1280.f, Canvas->SizeY/720.f);
 if (Scale <= 0 || ShowHeroes(Scale)) return;
 const float Width = Canvas->SizeX/Scale, Height = Canvas->SizeY/Scale;
 const float X = (Width-1280)/2, Y = (Height-720)/2;
 const float CX = Width/2, CY = Height/2;
 UFont* Face = GEngine->GetLargeFont();
 float SampleW=0, SampleH=0;
 GetTextSize(TEXT("Ag9"), SampleW, SampleH, Face, 1.f);
 auto Text = [&](const FString& T, float L,float Top,float Size,Color Tint,float Align=0.f,float MaxWidth=0.f) {
  float K = Size*Scale/FMath::Max(1.f,SampleH), TW=0, TH=0;
  if (Align || MaxWidth) GetTextSize(T,TW,TH,Face,K);
  if (MaxWidth>0 && TW>MaxWidth*Scale) {K*=MaxWidth*Scale/TW; TW=MaxWidth*Scale;}
  DrawText(T,Tint,L*Scale-Align*TW,Top*Scale,Face,K,false);
 };
 auto Box = [&](float L,float Top,float B,float H,Color Tint) {
  if (B>0 && H>0) DrawRect(Tint,L*Scale,Top*Scale,B*Scale,H*Scale);
 };
 auto Line = [&](float AX,float AY,float BX,float BY,Color Tint,float Stroke) {
  DrawLine(AX*Scale,AY*Scale,BX*Scale,BY*Scale,Tint,Stroke*Scale);
 };
 auto Image = [&](FString Name,float L,float Top,float B,float H) {
  if (!HudArt.Contains(Name)) {
   const FString Path = FString::Printf(TEXT("/Game/Tide/Hud/%s.%s"),*Name,*Name);
   HudArt.Add(Name, LoadObject<UTexture2D>(nullptr,*Path));
  }
  if (UTexture2D* Pic=HudArt.FindRef(Name).Get())
   DrawTexture(Pic,L*Scale,Top*Scale,B*Scale,H*Scale,0,0,1,1);
 };
 auto Press = [&](const FKey& Key) {
  const bool Down = PC->IsInputKeyDown(Key);
  const bool Edge = Down && !HeldKeys.Contains(Key);
  if (Down) HeldKeys.Add(Key); else HeldKeys.Remove(Key);
  return Edge || PC->WasInputKeyJustPressed(Key);
 };
 auto AnyPressed = [&](std::initializer_list<FKey> Keys) {
  bool Result=false;
  for (const FKey& Key:Keys) if (Press(Key)) Result=true;
  return Result;
 };
 auto Pause = [&](bool On) {
  UGameplayStatics::SetGamePaused(GetWorld(),On);
  C->Paused=On;
  OptionsOpen=false;
 };
 auto Home = [&]() {
  Pause(false); C->Shop=false; C->Exploring=false; C->Phase=ECorePhase::Menu; FrontHero=W->Hero;
 };
 const bool Menu=C->Phase==ECorePhase::Menu, End=C->Phase==ECorePhase::End;
 const bool Exploring=C->Exploring;
 const bool Buy=C->Phase==ECorePhase::Buy, Training=!Exploring && C->Phase==ECorePhase::Training;
 const bool Planted=C->Phase==ECorePhase::Planted;
 const bool Back=AnyPressed({EKeys::Escape, EKeys::Gamepad_Special_Right, EKeys::P});
 const bool Cancel=Press(EKeys::Gamepad_FaceButton_Right);
 const bool Toggle=AnyPressed({EKeys::B, EKeys::Gamepad_Special_Left});
 const bool Enter=Press(EKeys::Enter);
 const bool Accept=Press(EKeys::Gamepad_FaceButton_Bottom);
 if (Back || (Cancel && (Menu || C->Paused || End || C->Shop))) {
  if (OptionsOpen) OptionsOpen=false;
  else if (End) {Home();return;}
  else if (!Menu) {
   if (Cancel && C->Shop && !C->Paused) C->Shop=false;
   else Pause(!C->Paused);
  }
 } else if (Buy && !C->Paused && Toggle) C->Shop=!C->Shop;
 if (Buy && !C->Paused && Enter) {C->SkipBuy();return;}
 const bool Shop=Buy && C->Shop && !C->Paused;
 const int Page = OptionsOpen ? 1 : Menu ? 2 : C->Paused ? 3 : Shop ? 4 : End ? 5 : 0;
 const bool Cursor=Page!=0;
 if (Cursor!=CursorActive || LastPage<0) {
  CursorActive=Cursor;
  PC->bShowMouseCursor=Cursor;
  if (Cursor) {
   FInputModeGameAndUI Mode;
   Mode.SetHideCursorDuringCapture(false).SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
   PC->SetInputMode(Mode);
   PC->SetMouseLocation(Canvas->SizeX/2,Canvas->SizeY/2);
  } else {
   FInputModeGameOnly Mode;
   Mode.SetConsumeCaptureMouseDown(true);
   PC->SetInputMode(Mode);
  }
 }
 const bool PageChanged=LastPage!=Page;
 if (PageChanged) {LastPage=Page;FocusIndex=0;HeldKeys.Remove(EKeys::LeftMouseButton);}
 float MX=0,MY=0;
 const bool Mouse=Cursor && PC->GetMousePosition(MX,MY);
 MX/=Scale; MY/=Scale;
 // Commit on release to avoid carrying a held trigger into play.
 const bool Click=!PageChanged && Cursor && !PC->IsInputKeyDown(EKeys::LeftMouseButton) &&
   (HeldKeys.Contains(EKeys::LeftMouseButton) || (PC->WasInputKeyJustReleased(EKeys::LeftMouseButton) &&
     PC->WasInputKeyJustPressed(EKeys::LeftMouseButton)));
 if (Cursor) Press(EKeys::LeftMouseButton);
 const bool Prev=AnyPressed({EKeys::Up, EKeys::Left, EKeys::Gamepad_DPad_Up, EKeys::Gamepad_DPad_Left});
 const bool Next=AnyPressed({EKeys::Down, EKeys::Right, EKeys::Gamepad_DPad_Down, EKeys::Gamepad_DPad_Right});
 const int Counts[]={1,10,8,3,14,2};
 FocusIndex=(FocusIndex+Counts[Page]+int(Next)-int(Prev))%Counts[Page];
 int Index=0;
 auto Button=[&](float L,float Top,float B,float H,const FString& Title,bool Active=false,float HitAbove=0) {
  const bool Hover=Mouse && MX>=L && MX<L+B && MY>=Top-HitAbove && MY<Top+H;
  const bool Focus=Index++==FocusIndex;
  Box(L,Top,B,H,Active?Mint:Hover?Color(.05f,.17f,.21f):Tile);
  if (Focus || Hover) Box(L,Top,4,H,Active?White:Mint);
  Text(Title,L+B/2,Top+(H-21)/2,21,Active?Ink:White,.5f,B-18);
  return (Hover && Click) || (Focus && (Accept || (Enter && !Shop)));
 };
 auto Header=[&](const FString& Title) {
  Image(TEXT("Mark"),X+55,Y+32,50,50);
  Text(TEXT("FRACTURED"),X+119,Y+38,34,White);
  Text(Title,X+1216,Y+47,18,Mint,1);
  Box(X+60,Y+101,1156,1,Tile);
 };
 auto Quit=[&](){UKismetSystemLibrary::QuitGame(this,PC,EQuitPreference::Quit,false);};
 const int Seconds=FMath::Max(0,FMath::CeilToInt(C->Left));
 const FString Timer=FString::Printf(TEXT("%02d:%02d"),Seconds/60,Seconds%60);
 if (OptionsOpen) {
  Box(0,0,Width,Height,Ink);
  Header(TEXT("EINSTELLUNGEN"));
  const TCHAR* Rows[]={TEXT("Empfindlichkeit"),TEXT("Lautstärke"),TEXT("Bot-Stärke"),TEXT("Grafikqualität")};
  const FString Values[]={FString::Printf(TEXT("%.2f"),C->Sensitivity),FString::Printf(TEXT("%.0f %%"),100*C->Volume),DifficultyNames[C->Difficulty],QualityNames[C->Quality]};
  for (int I=0;I<4;++I) {
   const float Top=Y+154+I*66;
   Text(Rows[I],X+255,Top+10,23,White);
   Text(Values[I],X+840,Top+10,22,Mint,.5f);
   const bool Less=Button(X+655,Top,58,44,TEXT("-"));
   const bool More=Button(X+967,Top,58,44,TEXT("+"));
   const int Delta=int(More)-int(Less);
   if (!Delta) continue;
   if (I==0) C->Sensitivity=FMath::Clamp(C->Sensitivity+Delta*.1f,.1f,4.f);
   if (I==1) {C->Volume=FMath::Clamp(C->Volume+Delta*.1f,0.f,1.f);}
   if (I==2) C->Difficulty=FMath::Clamp(C->Difficulty+Delta,0,2);
   if (I==3) {
    C->Quality=FMath::Clamp(C->Quality+Delta,0,2);
    ApplyQuality();
   }
   SavePreferences();
  }
  Text(TEXT("Fadenkreuz"),X+255,Y+428,23,White);
  if (Button(X+655,Y+418,370,44,LargeReticle?TEXT("Groß"):TEXT("Kompakt"))) {
   LargeReticle=!LargeReticle;
   SavePreferences();
  }
  Text(TEXT("WASD   Bewegung     /     Shift   Sprint     /     Strg   Ducken     /     Leertaste   Springen"),CX,Y+500,18,Soft,.5f);
  Text(TEXT("Maus   Schießen & Zielen     /     R   Nachladen     /     Q + F   Fähigkeiten     /     E   Benutzen"),CX,Y+532,18,Soft,.5f);
  if (Button(CX-140,Y+602,280,52,TEXT("ZURÜCK"),true)) OptionsOpen=false;
  return;
 }
 if (Menu) {
  Box(0,0,Width,Height,Ink);
  Header(TEXT("NEO HARBOR    /    LOKAL"));
  Text(TEXT("J    /    3D-HELDENANSICHT"),X+60,Y+654,17,Mint);
  Text(TEXT("SPIELMODUS"),X+60,Y+130,18,Mint);
  if (Button(X+60,Y+167,379,56,TEXT("CORE BREAK     /     3 VS 3"),true)) C->Start(false,FrontHero);
  Text(TEXT("Core platzieren oder entschärfen"),X+60,Y+231,18,Soft);
  if (Button(X+60,Y+278,379,56,TEXT("TRAINING"))) C->Start(true,FrontHero);
  Text(TEXT("5 Ziele in 60 Sekunden"),X+60,Y+342,18,Soft);
  if (Button(X+60,Y+389,379,56,TEXT("ERKUNDUNG"))) C->Explore(FrontHero);
  Text(TEXT("Neo Harbor ohne Zeitlimit erkunden"),X+60,Y+453,18,Soft);
  if (Button(X+60,Y+522,379,49,TEXT("EINSTELLUNGEN"))) OptionsOpen=true;
  if (Button(X+60,Y+583,379,49,TEXT("BEENDEN"))) Quit();
  Box(X+514,Y+127,702,468,Panel);
  Image(Art[FrontHero],X+514,Y+127,702,468);
  Box(X+514,Y+510,702,85,Panel);
  Text(Heroes[FrontHero],X+536,Y+521,32,White);
  Text(Roles[FrontHero],X+537,Y+561,16,Mint);
  for (int I=0;I<2;++I) {
   Text(I?TEXT("F"):TEXT("Q"),X+835,Y+526+I*29,19,Mint);
   Text(Skills[FrontHero][I],X+874,Y+526+I*29,19,White);
  }
  for (int I=0;I<3;++I)
   if (Button(X+514+I*238,Y+609,226,52,Heroes[I],FrontHero==I)) FrontHero=I;
  return;
 }
 if (C->Paused) {
  Box(0,0,Width,Height,Color(.002f,.008f,.02f,.87f));
  Text(TEXT("PAUSE"),CX,Y+154,46,White,.5f);
  if (Button(CX-183,Y+251,366,56,TEXT("WEITERSPIELEN"),true)) Pause(false);
  if (Button(CX-183,Y+322,366,56,TEXT("EINSTELLUNGEN"))) OptionsOpen=true;
  if (Button(CX-183,Y+393,366,56,TEXT("HAUPTMENÜ"))) Home();
  return;
 }
 const bool Attack=C->AttackTeam()==S/5;
 const FString Side=Attack?TEXT("ANGRIFF"):TEXT("VERTEIDIGUNG");
 if (Shop) {
  Box(0,0,Width,Height,Color(.003f,.009f,.019f,.96f));
  Header(FString::Printf(TEXT("RUNDE %02d    /    %s    /    %s"),C->Round,*Side,*Timer));
  Text(TEXT("AUSRÜSTUNG"),X+60,Y+122,30,White);
  Text(FString::Printf(TEXT("%d CR"),C->Credits[S]),X+1216,Y+122,30,Gold,1);
  const FKey Hotkeys[]={EKeys::One,EKeys::Two,EKeys::Three,EKeys::Four,EKeys::Five};
  int Primary=0;
  for (int I=1;I<5;++I) if (W->Owns[I]) Primary=I;
  for (int I=0;I<5;++I) {
   const float L=X+60+233*I;
   const bool Affordable=C->Credits[S]+C->Price(Primary)>=C->Price(I);
   Box(L,Y+180,220,146,Tile);
   Text(FString::Printf(TEXT("%d   %s"),I+1,WeaponNames[I]),L+13,Y+193,22,White);
   Text(Categories[I],L+13,Y+221,17,Soft);
   if (I<3) Image(FString::Printf(TEXT("Gun%d"),I),L+30,Y+241,160,80);
   else {
    Text(FString::Printf(TEXT("%d"),I==3?5:12),L+13,Y+251,34,Mint);
    Text(TEXT("Schuss pro Magazin"),L+13,Y+291,16,Soft);
   }
   const FString PriceTag=FString::Printf(TEXT("%d CR"),C->Price(I));
   if (Button(L,Y+326,220,44,I==Primary?FString(TEXT("AUSGERÜSTET")):PriceTag,I==Primary,146) || Press(Hotkeys[I])) C->Buy(W,I);
   if (!Affordable) Box(L,Y+180,220,190,Color(0,0,.01f,.43f));
  }
  Text(TEXT("ENERGIESCHILD"),X+60,Y+404,18,Mint);
  Text(TEXT("HELD WECHSELN"),X+642,Y+404,18,Mint);
  for (int I=0;I<2;++I) {
   const int Points=(I+1)*25;
   const bool Equipped=W->ArmorCap==Points;
   const FString Label=Equipped?FString::Printf(TEXT("+%d   /   Ablegen"),Points):FString::Printf(TEXT("+%d   /   %d CR"),Points,C->Price(5+I));
   if (Button(X+60+264*I,Y+439,252,52,Label,Equipped)) C->Buy(W,5+I);
  }
  for (int I=0;I<3;++I)
   if (Button(X+642+195*I,Y+439,183,52,Heroes[I],W->Hero==I)) C->Buy(W,7+I);
  Text(TEXT("Beim Wechsel wird der Kaufpreis verrechnet."),X+60,Y+525,18,Soft,0,536);
  Text(TEXT("TEAMZIEL"),X+642,Y+525,18,Mint);
  for (int I=0;I<2;++I)
   if (Button(X+837+195*I,Y+513,183,42,I?TEXT("B"):TEXT("A"),C->TargetSite==I)) C->TargetSite=I;
  Box(X+60,Y+581,1156,1,Tile);
  Text(Attack?TEXT("Core an A oder B platzieren."):TEXT("A und B verteidigen. Aktiven Core entschärfen."),X+60,Y+617,22,White);
  if (Button(X+684,Y+602,207,54,TEXT("B   /   SCHLIESSEN"))) C->Shop=false;
  if (Button(X+904,Y+602,312,54,TEXT("ENTER   /   STARTEN"),true)) C->SkipBuy();
  return;
 }
 const bool Watching=W->HP<=0 && (Planted || C->Phase==ECorePhase::Live);
 const bool Board=(!Watching && PC->IsInputKeyDown(EKeys::Tab)) ||
  (Watching && PC->IsInputKeyDown(EKeys::M)) || (!Buy && PC->IsInputKeyDown(EKeys::Gamepad_Special_Left));
 if (End || (Board && !Training && !Exploring)) {
  Box(0,0,Width,Height,Color(.001f,.004f,.012f,.83f));
  const bool Drill=C->IsTraining;
  const FString Title=End?C->Message:FString::Printf(TEXT("CORE BREAK     /     RUNDE %02d"),C->Round);
  Text(Title,CX,Y+57,32,White,.5f,1000);
  if (Drill) {
   Text(FString::Printf(TEXT("%d / 5"),C->Kills[S]),CX,Y+253,86,Mint,.5f);
   Text(TEXT("ZERSTÖRTE ZIELE"),CX,Y+363,20,Soft,.5f);
  } else {
   for (int Team=0;Team<2;++Team) {
    const Color Accent=Team?Red:Mint;
    const float Top=Y+119+Team*221;
    Box(CX-390,Top,780,194,Panel);
    Box(CX-390,Top,4,194,Accent);
    Text(FString::Printf(TEXT("%02d    %s"),C->Scores[Team],Team?TEXT("RIVALEN"):TEXT("DEIN TEAM")),CX-365,Top+13,23,Accent);
    Text(TEXT("STATUS"),CX-46,Top+16,16,Soft);
    Text(TEXT("KILLS"),CX+140,Top+16,16,Soft,.5f);
    Text(TEXT("TODE"),CX+285,Top+16,16,Soft,.5f);
    for (int Row=1;Row<=3;++Row) {
     const int SlotIndex=Team*5+Row;
     ACrewWalker* Mate=C->Players[SlotIndex];
     if (!Mate) continue;
     const float TY=Top+10+Row*45;
     if (SlotIndex==S) Box(CX-377,TY-6,753,37,Tile);
     Text(FString::Printf(TEXT("%s    %s"),Heroes[Mate->Hero],SlotIndex==S?TEXT("/   DU"):TEXT("")),CX-365,TY,20,White);
     Text(Mate->HP>0?TEXT("AKTIV"):TEXT("AUS"),CX-46,TY,18,Mate->HP>0?Accent:Soft);
     Text(FString::FromInt(C->Kills[SlotIndex]),CX+140,TY,20,White,.5f);
     Text(FString::FromInt(C->Deaths[SlotIndex]),CX+285,TY,20,White,.5f);
    }
   }
  }
  if (End) {
   if (Button(CX-300,Y+601,290,54,TEXT("ERNEUT SPIELEN"),true)) C->Start(Drill,W->Hero);
   if (Button(CX+10,Y+601,290,54,TEXT("HAUPTMENÜ"))) Home();
  }
  return;
 }

 // North-up plan. Use the same cover footprints and destruction state as gameplay.
 const float MapK=.020f, MapX=128, MapY=100;
 Box(20,20,216,160,Panel);
 for (int I=0; I<Tide::count; ++I) {
  const auto& Part=Tide::layout[I];
  if (Part.z+Part.dz<90 || Part.z>210 || (!Part.is("Solid") && !Part.health())) continue;
  if (W->Arena && W->Arena->Rules.states[I].broken) continue;
  Box(MapX+(Part.x-Part.dx*.5)*MapK,MapY+(Part.y-Part.dy*.5)*MapK,
   FMath::Max(1.f,float(Part.dx*MapK)),FMath::Max(1.f,float(Part.dy*MapK)),Color(.062f,.102f,.15f));
 }
 if (!Training) for (int I=0;I<2;++I) {
  const float SiteY=MapY+(I?48:-48);
  const bool Active=Planted && ((C->CoreLocation.Y>0)==(I==1));
  const bool Target=!Exploring && !Planted && I==C->TargetSite;
  Box(MapX+18,SiteY-10,20,20,Active?Red:Target?Mint:Gold);
  Text(I?TEXT("B"):TEXT("A"),MapX+28,SiteY-9,17,Ink,.5f);
 }
 for (int I=S/5*5;I<S/5*5+5;++I) {
  ACrewWalker* Mate=C->Players[I];
  if (!Mate || Mate->HP<=0 || ((Training || Exploring) && I!=S)) continue;
  const FVector Pos=Mate->GetActorLocation();
  const float PX=MapX+Pos.X*MapK,PY=MapY+Pos.Y*MapK;
  if (I==S) {
   const FVector Look=FRotator(0,PC->GetControlRotation().Yaw,0).Vector();
   Line(PX,PY,PX+Look.X*14,PY+Look.Y*14,White,2);
  }
  Box(PX-3,PY-3,6,6,I==S?White:Mint);
 }
 Box(CX-165,20,330,66,Panel);
 if (Exploring) {
  // Draw the infinity symbol even when the engine font lacks the glyph.
  float LX=CX,LY=42;
  for (int I=1;I<=40;++I) {
   const float Angle=I*(2.f*PI/40.f);
   const float PX=CX+21.f*FMath::Sin(Angle),PY=42+9.f*FMath::Sin(2.f*Angle);
   Line(LX,LY,PX,PY,Mint,3);
   LX=PX; LY=PY;
  }
  Text(TEXT("ERKUNDUNG"),CX,62,15,Soft,.5f);
 } else {
  Text(Timer,CX,26,32,Planted||Seconds<10?Red:White,.5f);
  Text(Training?TEXT("TRAINING"):Planted?TEXT("CORE AKTIV"):Buy?TEXT("KAUFPHASE"): *Side,CX,62,15,Soft,.5f);
 }
 if (Training) {
  Text(FString::Printf(TEXT("%d / 5"),C->Kills[S]),CX-112,36,23,Mint,.5f);
  Text(TEXT("ZIELE"),CX+112,39,17,Soft,.5f);
 } else if (!Exploring) {
  if (!Planted) {
   Box(20,180,216,28,Panel);
   Text(C->TargetSite==0?TEXT("TEAMZIEL   /   A"):TEXT("TEAMZIEL   /   B"),MapX,185,16,Mint,.5f);
  }
  for (int Team=0;Team<2;++Team) {
   const float L=CX+(Team?108:-108);
   Text(FString::FromInt(C->Scores[Team]),L,28,30,Team?Red:Mint,.5f);
   for (int I=1;I<=3;++I) {
    ACrewWalker* Unit=C->Players[Team*5+I];
    Box(L-26+18*(I-1),67,14,4,Unit && Unit->HP>0?(Team?Red:Mint):Tile);
   }
  }
 }
 if (C->Phase==ECorePhase::Result || Buy || W->HP<=0) {
  Box(CX-275,109,550,48,Panel);
  FString Banner=C->Phase==ECorePhase::Result?C->Message:Buy?FString(TEXT("B   Einkauf      /      ENTER   Runde starten")):FString(TEXT("CORE-KAMERA     /     M   Übersicht"));
  if (Watching && C->Spectating>=0 && C->Spectating<10 && C->Players[C->Spectating]) {
   Banner=FString::Printf(TEXT("ZUSCHAUEN    /    %s"),Heroes[C->Players[C->Spectating]->Hero]);
   if (C->Players[1] && C->Players[3] && C->Players[1]->HP>0 && C->Players[3]->HP>0)
    Banner+=TEXT("    /    TAB wechseln");
   Banner+=TEXT("    /    M Übersicht");
  }
  Text(Banner,CX,120,23,White,.5f,520);
 }
 if (W->HP<=0 || C->Phase==ECorePhase::Result) return;
 const int Gun=W->Equipped;
 const float Now=GetWorld()->GetTimeSeconds();
 const float Bottom=Height-29;
 Box(23,Bottom-93,298,93,Panel);
 Text(FString::FromInt(W->HP),39,Bottom-87,41,W->HP<=50?Red:White);
 Text(Heroes[W->Hero],300,Bottom-78,20,Soft,1);
 Text(FString::Printf(TEXT("+%d"),W->Armor+W->Bonus),142,Bottom-76,22,Blue);
 Box(40,Bottom-39,260,5,Tile);
 Box(40,Bottom-39,260*FMath::Clamp((W->Armor+W->Bonus)/50.f,0.f,1.f),5,Blue);
 for (int I=0;I<10;++I) {
  Box(40+26*I,Bottom-27,24,11,Tile);
  Box(40+26*I,Bottom-27,24*FMath::Clamp((W->HP-I*20)/20.f,0.f,1.f),11,W->HP<=50?Red:Mint);
 }
 for (int I=0;I<2;++I) {
  const float L=CX-183+I*187;
  const float CD=(I?W->ReadyF:W->ReadyQ)-W->Clock();
  Box(L,Bottom-58,179,58,Panel);
  Box(L,Bottom-3,179,3,CD>0?Soft:Mint);
  Text(I?TEXT("F"):TEXT("Q"),L+16,Bottom-44,25,CD>0?Soft:Mint);
  Text(CD>0?FString::Printf(TEXT("%.1f s"),CD):FString(Skills[W->Hero][I]),L+50,Bottom-41,19,White,0,118);
 }
 Box(Width-317,Bottom-93,294,93,Panel);
 Text(WeaponNames[Gun],Width-298,Bottom-80,20,White);
 Text(Gun==2?(W->Burst?TEXT("V   Salve"):TEXT("V   Auto")):Categories[Gun],Width-298,Bottom-46,16,Soft,0,130);
 Text(FString::FromInt(W->Ammo),Width-104,Bottom-79,43,W->Ammo<4?Gold:White,1);
 Text(W->Reserve[Gun]<0?FString(TEXT("/ --")):FString::Printf(TEXT("/ %d"),W->Reserve[Gun]),Width-93,Bottom-61,19,Soft);
 for (const auto& Pt:W->Points) {
  FVector2D Pix;
  if (PC->ProjectWorldLocationToScreen(Pt.At,Pix,true)) {
   Box(Pix.X/Scale-13,Pix.Y/Scale-13,26,26,Panel);
   Text(Pt.Warning?TEXT("!"):TEXT("+"),Pix.X/Scale,Pix.Y/Scale-12,23,Pt.Warning?Red:Mint,.5f);
  }
 }
 if (Now<W->SpottedUntil) {
  Box(CX-66,99,132,32,Panel);
  Box(CX-66,99,132,2,Red);
  Text(TEXT("GEORTET"),CX,105,19,Red,.5f);
 }
 if (Now<W->BreakUntil) {
  Box(CX-116,CY+39,232,28,Panel);
  Text(TEXT("SCHILD GEBROCHEN"),CX,CY+44,17,Blue,.5f);
 }
 if (Now<W->HurtUntil) {
  Box(0,0,Width,6,Red);Box(0,Height-6,Width,6,Red);
  Box(0,0,6,Height,Red);Box(Width-6,0,6,Height,Red);
  const FVector Delta=W->IncomingFrom-W->GetActorLocation();
  if (Delta.SizeSquared2D()>1.) {
   // UE yaw grows clockwise. Project the attacker's bearing onto a screen-space arc.
   const float Bearing=FMath::DegreesToRadians(float(Delta.Rotation().Yaw-PC->GetControlRotation().Yaw));
   for (int I=-8;I<8;++I) {
    const float A=Bearing+I*.052f, B=A+.052f;
    Line(CX+134*FMath::Sin(A),CY-134*FMath::Cos(A),
         CX+134*FMath::Sin(B),CY-134*FMath::Cos(B),Red,8.f-.7f*FMath::Abs(I+.5f));
   }
   const float DX=FMath::Sin(Bearing),DY=-FMath::Cos(Bearing);
   for (int I:{-1,1})
    Line(CX+151*DX,CY+151*DY,CX+139*DX+I*8*DY,CY+139*DY-I*8*DX,Red,3);
  }
 }
 const float Gap=FMath::Clamp(W->Spread*5.f,3.f,23.f);
 const float Arm=LargeReticle?11.f:6.f;
 for (int I : {-1,1}) {
  for (int J=0;J<2;++J) {
   const float Stroke=(LargeReticle?3.f:1.75f)+(J?0:2);
   Line(CX+I*Gap,CY,CX+I*(Gap+Arm),CY,J?White:Ink,Stroke);
   Line(CX,CY+I*Gap,CX,CY+I*(Gap+Arm),J?White:Ink,Stroke);
  }
  if (Now<W->HitUntil) for (int J : {-1,1})
   Line(CX+I*7,CY+J*7,CX+I*15,CY+J*15,W->LastHead?Red:Mint,3);
 }
 Box(CX-1,CY-1,2,2,Mint);
 FString Prompt;
 float Fraction=0;
 if (!Training && !Exploring && !Buy && W->Arena && Attack!=Planted) {
  const FVector Pos=W->GetActorLocation();
  const bool OnSite=Planted?W->Arena->IsSite(Pos,C->CoreLocation.Y<0):
   (W->Arena->IsSite(Pos,true) || W->Arena->IsSite(Pos,false));
  if (OnSite) Prompt=Planted?TEXT("E halten    /    Entschärfen"):TEXT("E halten    /    Platzieren");
 }
 if (C->Carrier==S) Fraction=C->Progress[S];
 if (Prompt.IsEmpty() && W->Arena) {
  const int SwitchIndex=W->Arena->Aim(W);
  if (Tide::valid(SwitchIndex) && Tide::layout[SwitchIndex].is("Switch")) {
   Prompt=TEXT("E halten    /    Schalter");
   Fraction=W->Hold/2.f;
  }
 }
 if (W->Task==3 || W->Task>=11) {
  Prompt=TEXT("Nachladen");
  if (W->Span>0) Fraction=1-W->Busy/W->Span;
 }
 if (!Prompt.IsEmpty()) {
  Box(CX-156,CY+72,312,44,Panel);
  Text(Prompt,CX,CY+81,20,White,.5f);
  Box(CX-156,CY+112,312*FMath::Clamp(Fraction,0.f,1.f),4,Mint);
 }
}
