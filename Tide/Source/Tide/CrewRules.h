#pragma once
#include "WeaponRules.h"
namespace Crew {
struct Skill {float duration,event,cooldown;};
inline constexpr Skill skills[3][2]={
 {{.17f,0,5},{1.2f,19.f/30,10}},
 {{.8f,14.f/30,10},{.6f,10.f/30,16}},
 {{1.1f,20.f/30,18},{.55f,.3f,14}}
};
inline constexpr int capacity[]={12,32,24,5,12},damage[]={32,20,23,13,54};
inline constexpr int reserves[]={36,96,72,-1,-1};
inline constexpr float reloadTimes[]={1.4f,1.8f,2.1f,.6f,2.2f};
inline float reload(int gun,bool fast){return reloadTimes[gun]*(fast?.7f:1.f);}
inline bool OrionShot(double seconds,double& available,int& rounds,bool busy){
 if(busy||rounds<=0||seconds<available)return false;
 available=seconds+.28;--rounds;return true;
}
inline void absorb(int& amount,int& pool){int n=amount<pool?amount:pool;pool-=n;amount-=n;}
inline void hurt(int amount,int& hp,int& armor,int& temp){
 absorb(amount,temp);absorb(amount,armor);absorb(amount,hp);
}
inline int heal(int h){return h<=0?0:h>135?200:h+65;}
inline int refill(int gun,int loaded,int& reserve){
 if(!valid(gun)||gun==3||loaded<0||loaded>=capacity[gun])return loaded;
 int missing=capacity[gun]-loaded;
 int add=reserve<0||reserve>=missing?missing:reserve;
 if(reserve>=0)reserve-=add;
 return loaded+add;
}
}
