#include "../Source/Tide/CrewRules.h"
#include <cassert>
#include <cstdio>
int main(){
 using namespace Crew;
 for(int i=0;i<5;i++){
  const auto& p=profiles[i];
  for(int j=0;j<8;j++)assert(hit(i,p.metres[j],Zone::Body)==p.power[j]);
  assert(hit(i,p.range+.1f,Zone::Head)==0);
  assert(hit(i,0,Zone::Head)>hit(i,0,Zone::Body));
  assert(hit(i,0,Zone::Leg)<hit(i,0,Zone::Arm));
  assert(slow(i,true)*2==slow(i,false));
  assert(spread(i,1,0,false,0)<spread(i,0,0,false,0));
  assert(spread(i,1,0,false,0)<spread(i,1,6,true,1));
  TriggerState t;
  assert(t.fire(0,i,2,true));
  assert(!t.fire(.01,i,1,false));
  assert(t.fire(1,i,1,false)==(i==1||i==2));
  t.held=false;
  assert(!t.fire(2,i,0,true));
 }
 assert(hit(2,35,Zone::Body)==22&&hit(2,0,Zone::Head)==40);
 assert(zone(.93f,0)==Zone::Head&&zone(.65f,.82f)==Zone::Arm);
 TriggerState v;v.burst=true;
 assert(v.fire(0,2,4,true));v.held=false;
 assert(v.fire(.1,2,3,false)&&v.fire(.2,2,2,false));
 assert(!v.fire(.3,2,1,true));v.held=false;
 assert(v.fire(.49,2,1,true)&&v.remaining==0);
 int reserve=10;
 assert(refill(2,20,reserve)==24&&reserve==6);
 assert(refill(2,2,reserve)==8&&reserve==0);
 assert(refill(2,0,reserve)==0);
 reserve=-1;
 assert(refill(4,7,reserve)==12&&reserve==-1);
 assert(refill(3,1,reserve)==1);
 assert(heal(100)==165);
 int hp=200,armor=50,bonus=25;
 hurt(80,hp,armor,bonus);
 assert(!armor&&!bonus&&hp==195&&heal(hp)==200&&heal(0)==0);
 puts("PASS: five weapon curves, zones, ADS, armor, cadence, burst and reload compatibility");
}
