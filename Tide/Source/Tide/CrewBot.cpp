#include "CrewBot.h"
#include "BotRules.h"
#include "CoreBreak.h"
#include "Crew.h"
#include "CrewRules.h"
#include "Engine/World.h"
#include "GameFramework/CharacterMovementComponent.h"

namespace TideBot {
static Point flat(FVector p){return {p.X,p.Y};}
static FVector world(Point p){return FVector(p.x,p.y,94);}
static bool visible(ACrewWalker& self,ACrewWalker& target){
 FCollisionQueryParams params;params.AddIgnoredActor(&self);
 FHitResult hit;
 return self.GetWorld()->LineTraceSingleByChannel(hit,self.GetPawnViewLocation(),
  target.GetActorLocation()+FVector(0,0,30),ECC_Visibility,params)&&hit.GetActor()==&target;
}
static FVector site(int lane){return FVector(1400,2400*lane,94);}
}

ACrewBot::ACrewBot(){
 PrimaryActorTick.bCanEverTick=true;
 PrimaryActorTick.bStartWithTickEnabled=true;
}

void ACrewBot::Purchase(ACrewWalker& W,ACoreBreak& Match){
 Purchased=true;Flanked=Pressed=false;
 Enemy.Reset();Patient.Reset();Path.Reset();
 NextScan=NextPath=NextSkill=NextCover=HideUntil=ForgetAt=0;
 NextBurst=BurstEnd=NextPress=NextError=0;
 Lane=Match.Round%2?-1:1;
 // Choose once: a second armor order would sell the first one.
 const int Preferred=TideBot::preferredGun(W.Hero,Match.Round);
 for(int Gun:{Preferred,1})if(Match.Credits[W.Slot]>=ACoreBreak::Price(Gun)){
  Match.Buy(&W,Gun);break;
 }
 for(int Shield:{6,5})if(Match.Credits[W.Slot]>=ACoreBreak::Price(Shield)){
  Match.Buy(&W,Shield);break;
 }
}

void ACrewBot::Observe(ACrewWalker& W,ACoreBreak& Match,double Now){
 NextScan=Now+.09;
 const FVector Here=W.GetActorLocation(),Front=GetControlRotation().Vector();
 ACrewWalker* Seen=nullptr;
 double Best=1e9,Sound=1e9;
 Patient.Reset();
 for(ACrewWalker* Other:Match.Players){
  if(!Other||Other==&W||Other->HP<=0)continue;
  const FVector Delta=Other->GetActorLocation()-Here;
  const double Range=Delta.Size();
  if(Other->Slot/5==W.Slot/5){
   if(W.Hero==1&&Range<1400&&Other->HP<165&&(!Patient.IsValid()||Patient->HP>Other->HP)
      &&TideBot::visible(W,*Other))Patient=Other;
   continue;
  }
  if(Range<Sound&&TideBot::heard(Other->GetVelocity().Size2D(),Range,Other->ShotTime>0&&Now-Other->ShotTime<.25)){
   Sound=Range;LastContact=Other->GetActorLocation().GridSnap(150);ForgetAt=Now+1.6;
  }
  if(Range>240&&FVector::DotProduct(Delta.GetSafeNormal2D(),Front)<.38)continue;
  double Score=Range-(Enemy.Get()==Other?400:0)-(Other->Slot==Match.Carrier?850:0);
  if(Score<Best&&TideBot::visible(W,*Other)){Best=Score;Seen=Other;}
 }
 if(!W.Points.IsEmpty()&&W.Points.Last().End>W.Clock()){
  LastContact=W.Points.Last().At;ForgetAt=Now+1.;
 }
 if(Seen){
  if(Seen!=Enemy.Get()){
   ReactAt=Now+TideBot::reaction(Match.Difficulty);
   NextError=0;
  }
  LastContact=Seen->GetActorLocation();ForgetAt=Now+2.6;
 }
 Enemy=Seen;
}

FVector ACrewBot::Objective(ACrewWalker& W,ACoreBreak& Match,double Now){
 const FVector Here=W.GetActorLocation();
 const bool Attack=W.Slot/5==Match.AttackTeam();
 const int SquadRole=W.Slot%5-2;
 if(Match.Phase==ECorePhase::Planted){
  const FVector Site=TideBot::site(Match.CoreLocation.Y<0?-1:1);
  // Cover distinct approaches while an ally holds the interaction.
  if(Attack||Match.Carrier>=0)return Site+FVector(SquadRole*450,-SquadRole*180,0);
  return Site+FVector(SquadRole*130,0,0);
 }
 if(Attack){
  // The selected lane is a team order, even when the player takes a flank.
  if(W.Slot<5)Lane=Match.TargetSite==0?-1:1;
  // Opposite wing rotates behind defenders via the central passage.
  if(SquadRole==-Lane&&!Flanked&&Match.Left>16){
   Flanked=Here.X>=0;
   if(!Flanked)return FVector(200,0,94);
  }
  return TideBot::site(Lane)+FVector(SquadRole*130,0,0);
 }
 // Hold both sites and mid. Rotate on a teammate's recent contact.
 if(ForgetAt>Now)return LastContact;
 for(ACrewWalker* Ally:Match.Players){
  if(!Ally||Ally==&W||Ally->HP<=0||Ally->Slot/5!=W.Slot/5)continue;
  const auto* FriendBot=Cast<ACrewBot>(Ally->GetController());
  if(FriendBot&&FriendBot->ForgetAt>Now)return FriendBot->LastContact;
  if(Ally->HurtUntil>Now)return Ally->GetActorLocation();
 }
 if(!SquadRole)return FVector(450,0,94);
 return TideBot::site(SquadRole)+FVector(200,-SquadRole*150,0);
}

void ACrewBot::Navigate(ACrewWalker& W,ACoreBreak& Match,FVector Goal,double Now){
 const FVector Here=W.GetActorLocation();
 const bool Urgent=Match.Left<9;
 const bool Retreat=!Urgent&&Enemy.IsValid()&&Now>=NextCover&&
  (W.HP<120||W.Ammo<=2||W.HurtUntil>Now||W.Task==3);
 if(Urgent)HideUntil=0;
 if(Retreat||(Now>=HideUntil&&(Now>=NextPath||FVector::Dist2D(Goal,LastGoal)>250))){
  TideBot::Grid Grid(W.Arena->Rules);
  for(ACrewWalker* Peer:Match.Players)
   if(Peer&&Peer!=&W&&Peer->HP>0&&Peer->Slot/5==W.Slot/5)
    Grid.avoid(TideBot::flat(Peer->GetActorLocation()));
  const auto Start=TideBot::flat(Here);
  std::vector<TideBot::Point> Route;
  if(Retreat){
   NextCover=Now+3.4;
   FCollisionQueryParams Params;
   for(ACrewWalker* Unit:Match.Players)if(Unit)Params.AddIgnoredActor(Unit);
   const FVector Threat=Enemy->GetPawnViewLocation();
   int Samples=0;
   Route=Grid.cover(Start,TideBot::flat(Threat),[&](TideBot::Point P){
    // Sample one in four cells, ignoring actors as temporary occluders.
    return ++Samples%4==0&&GetWorld()->LineTraceTestByChannel(Threat,
     TideBot::world(P)+FVector(0,0,70),ECC_Visibility,Params);
   });
   if(!Route.empty())HideUntil=Now+(W.Ammo<=2?2.1:1.35);
  }
  if(Route.empty())Route=Grid.route(Start,TideBot::flat(Goal));
  Path.Reset();
  for(auto P:Route)Path.Add(TideBot::world(P));
  NextPath=Now+.5;LastGoal=Goal;
 }
 while(!Path.IsEmpty()&&FVector::Dist2D(Here,Path[0])<43)
  Path.RemoveAt(0,1,EAllowShrinking::No);
 const bool Run=!Path.IsEmpty()&&!Enemy.IsValid()&&(Urgent||Now>ForgetAt)&&Path.Num()>8;
 if(Run!=W.LocalSprint){W.LocalSprint=Run;W.Sprint(Run);}
 if(Path.IsEmpty())return;
 // A stationary shooter holds the angle, except when the clock forces a push.
 if(!Urgent&&Enemy.IsValid()&&Now>=HideUntil&&W.Ammo>0&&W.Equipped!=3&&
    FVector::Dist2D(Here,LastContact)<Crew::profiles[W.Equipped].range*100)return;
 FVector Direction=(Path[0]-Here).GetSafeNormal2D();
 for(ACrewWalker* Peer:Match.Players){
  if(!Peer||Peer==&W||Peer->HP<=0||Peer->Slot/5!=W.Slot/5)continue;
  const FVector ToPeer=Peer->GetActorLocation()-Here;
  if(ToPeer.Size2D()<105&&FVector::DotProduct(Direction,ToPeer)>0){
   Direction+=FVector(-Direction.Y,Direction.X,0)*.8;
   break;
  }
 }
 W.AddMovementInput(Direction.GetSafeNormal2D());
}

void ACrewBot::Fight(ACrewWalker& W,ACoreBreak& Match,double Now,float Dt){
 const FVector Here=W.GetActorLocation(),Eye=W.GetPawnViewLocation();
 ACrewWalker* Target=Enemy.Get();
 const int Level=Match.Difficulty,Gun=W.Equipped;
 const bool Engage=Target&&Now>=ReactAt;
 FVector Look=Here+FVector(W.Slot/5==Match.AttackTeam()?500:-500,0,0);
 if(!Path.IsEmpty())Look=Path[FMath::Min(3,Path.Num()-1)];
 if(Now<ForgetAt)Look=LastContact;
 Look.Z=Eye.Z;
 if(Target){
  if(Now>=NextError){
   NextError=Now+.19;
   AimError=FMath::VRand()*(Level==0?64.:Level==1?39.:19.);
  }
  Look=Target->GetActorLocation()+FVector(0,0,22+Level*9)+AimError;
 }
 if(W.Hero==1&&W.Task==1&&Patient.IsValid())Look=Patient->GetActorLocation();
 const FRotator Wanted=(Look-Eye).Rotation();
 FRotator View=FMath::RInterpConstantTo(GetControlRotation(),Wanted,Dt,175.f+Level*58.f);
 SetControlRotation(View);W.FaceRotation(View,Dt);
 const bool Aligned=FVector::DotProduct(View.Vector(),Wanted.Vector())>.9994;
 const bool Aim=Engage&&Now>=HideUntil&&!W.Task&&FVector::Dist2D(Here,Look)>450;
 if(Aim!=W.Scoped)W.Command(Aim?9:8);
 if(!W.Task&&W.Ammo==0&&W.Reserve[Gun]==0&&Gun!=0){
  W.Command(20);W.TriggerGun(false);return;
 }
 if(!W.Task&&W.Reserve[Gun]!=0&&(!W.Ammo||(!Target&&Match.Left>9&&W.Ammo<=Crew::capacity[Gun]/3)))
  W.Command(3);
 if(!W.Task&&Now>=NextSkill&&Match.Left>7&&W.Ammo>0){
  const bool Q=W.Clock()>=W.ReadyQ,F=W.Clock()>=W.ReadyF;
  int Use=0;
  if(!W.Hero){
   if(F&&W.HP<150&&!Target)Use=2;
   else if(Q&&Engage&&Aligned&&FVector::Dist2D(Here,Look)>950&&Now>=HideUntil)Use=1;
  }else if(W.Hero==1){
   if(F&&Engage)Use=2;
   else if(Q&&!Target&&(W.HP<165||Patient.IsValid()))Use=1;
  }else if(W.Hero==2){
   if(F&&Now<ForgetAt&&!Engage&&Aligned)Use=2;
   else if(Q&&!Target&&FVector::Dist2D(Here,TideBot::site(Here.Y<0?-1:1))<850)Use=1;
  }
  if(Use){W.Command(Use);NextSkill=Now+2;}
 }
 bool Down=false;
 if(Engage&&Aligned&&!W.Task&&W.Ammo>0&&FVector::Dist2D(Here,Look)<Crew::profiles[Gun].range*100&&
    TideBot::visible(W,*Target)){
  if(Crew::automatic(Gun,false)){
   if(Now>=NextBurst){BurstEnd=Now+.34+.08*Level;NextBurst=BurstEnd+.32-.08*Level;}
   Down=Now<BurstEnd;
  }else if(!Pressed&&Now>=NextPress){
   Down=true;NextPress=Now+Crew::profiles[Gun].interval+.13-.05*Level;
  }
 }
 W.TriggerGun(Down);Pressed=Down;
}

void ACrewBot::Tick(float Dt){
 Super::Tick(Dt);
 auto* W=Cast<ACrewWalker>(GetPawn());
 if(!HasAuthority()||!W||!W->Arena||W->Slot<0)return;
 auto* Match=ACoreBreak::Get(GetWorld());
 if(!Match||Match->Paused)return;
 if(Match->Phase==ECorePhase::Buy){
  if(!Purchased)Purchase(*W,*Match);
  return;
 }
 Purchased=false;
 if(Match->Phase!=ECorePhase::Live&&Match->Phase!=ECorePhase::Planted)return;
 if(W->HP<=0){Match->Interact(W,false);return;}
 const double Now=GetWorld()->GetTimeSeconds();
 if(Now>=NextScan)Observe(*W,*Match,Now);
 if(Enemy.IsValid()&&Enemy->HP<=0)Enemy.Reset();
 const bool Planted=Match->Phase==ECorePhase::Planted;
 const bool Attack=W->Slot/5==Match->AttackTeam();
 const FVector Here=W->GetActorLocation();
 const bool Inside=Planted?W->Arena->IsSite(Here,Match->CoreLocation.Y<0):
  (Attack&&W->Slot<5?W->Arena->IsSite(Here,Match->TargetSite==0):
    (W->Arena->IsSite(Here,true)||W->Arena->IsSite(Here,false)));
 const bool Use=TideBot::wantsCore(W->Slot,Match->Carrier,Attack,Planted,Inside,
  W->Task!=0,Enemy.IsValid(),Match->Left);
 Match->Interact(W,Use);
 if(Use||!Match->CanAct(W)){
  W->TriggerGun(false);Pressed=false;
  W->GetCharacterMovement()->StopMovementImmediately();
  return;
 }
 Navigate(*W,*Match,Objective(*W,*Match,Now),Now);
 Fight(*W,*Match,Now,Dt);
}
