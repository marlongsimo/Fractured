#pragma once
#include <cmath>

namespace Crew {
enum class Zone {Body,Head,Abdomen,Arm,Leg};
struct Ballistics {
 float interval,range,slow,slowSeconds,hip,ads,motion,air,bloom,rise,drift,recovery,aimSeconds,move,head;
 int metres[8],power[8],period;
 float pattern[12];
};
// Unity Spark/Rift/Vesper72, followed by the two Crew additions.
// Distances use metres, cone/recoil use degrees, all times use seconds.
inline constexpr Ballistics profiles[]={
 {60.f/215,60,.12f,.2f,1.4f,.12f,.22f,1.1f,.16f,1.1f,.25f,4.1f,.18f,1,1.85f,
  {0,10,15,20,30,40,50,60},{32,32,32,29,23,19,17,17},5,{0,.65f,-.4f,.75f,-.3f}},
 {.075f,60,.18f,.25f,1.5f,.23f,.2f,1.1f,.17f,.52f,.42f,3.9f,.2f,1,1.5f,
  {0,12,15,20,30,40,50,60},{20,20,16,14,11,9,8,8},12,{.1f,.35f,.45f,.75f,.9f,.4f,-.4f,-.9f,-1,-.8f,-.25f,.25f}},
 {.1f,60,.28f,.35f,1.65f,.065f,.26f,1.2f,.11f,.68f,.29f,4.3f,.24f,.95f,1.75f,
  {0,10,15,20,30,40,50,60},{23,23,23,23,23,20,18,17},10,{0,.25f,.5f,.75f,.9f,.45f,-.4f,-.9f,-.85f,-.35f}},
 {.2f+16.f/30,32,.34f,.42f,.9f,.32f,.21f,1.3f,.15f,3.f,.5f,5.f,.24f,.91f,1.4f,
  {0,5,8,12,16,20,26,32},{13,13,12,10,8,6,5,4},3,{.4f,-.6f,.2f}},
 {.28f,150,.36f,.42f,2.4f,.025f,.32f,1.6f,.2f,1.85f,.28f,4.7f,.28f,.89f,1.95f,
  {0,15,25,40,55,75,100,150},{54,54,54,54,52,49,45,38},4,{.25f,-.4f,.35f,-.25f}}
};
inline constexpr bool valid(int i){return i>=0&&i<5;}
inline constexpr bool automatic(int i,bool burst){return i==1||(i==2&&!burst);}
inline Zone zone(float height,float side){
 if(height>=.83f)return Zone::Head;
 if(height<.4f)return Zone::Leg;
 if(std::abs(side)>.64f)return Zone::Arm;
 return height<.57f?Zone::Abdomen:Zone::Body;
}
inline int hit(int gun,float metres,Zone part,float factor=1){
 if(!valid(gun)||metres<0||metres>profiles[gun].range||factor<=0)return 0;
 const auto& p=profiles[gun];
 for(int i=1;i<8;i++){
  if(metres>p.metres[i])continue;
  const float t=(metres-p.metres[i-1])/(p.metres[i]-p.metres[i-1]);
  const float scale=part==Zone::Head?p.head:part==Zone::Arm?.85f:part==Zone::Leg?.75f:1.f;
  return int(std::round((p.power[i-1]+t*(p.power[i]-p.power[i-1]))*scale*factor));
 }
 return 0;
}
inline float spread(int gun,float ads,float speed,bool falling,float bloom){
 const auto& p=profiles[gun];
 return p.hip+(p.ads-p.hip)*ads+speed*p.motion+(falling?p.air:0)+bloom*p.bloom;
}
inline float slow(int gun,bool shield){return profiles[gun].slow*(shield?.5f:1.f);}

// Only the server advances this trigger. A held key can repeat automatic
// fire, but never turns a pistol, shotgun, DMR or burst into full auto.
struct TriggerState {
 bool held=false,burst=false;
 int remaining=0,index=0;
 double next=0,last=-10;
 void cancel(){held=false;remaining=0;}
 bool fire(double now,int gun,int rounds,bool press){
  if(!valid(gun)||rounds<=0)return false;
  const bool chain=held||remaining>0;
  if(press){
   if(held)return false;
   held=true;
  }
  if(now+.00001<next)return false;
  if(!press&&!remaining&&!(held&&automatic(gun,burst)))return false;
  if(gun==2&&burst&&!remaining)remaining=rounds<3?rounds:3;
  const double gap=profiles[gun].interval;
  index=now-last>gap+.2?0:index+1;
  last=now;
  next=(chain&&next>now-gap*.75?next:now)+gap;
  if(remaining&&--remaining==0)next+=.18;
  return true;
 }
};
}
