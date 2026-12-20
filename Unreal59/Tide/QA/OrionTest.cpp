#include "../Source/Tide/CrewRules.h"
#include <cassert>
#include <cstdio>
int main(){
 double next=0;int left=Crew::capacity[4];assert(left==12);
 assert(!Crew::OrionShot(0,next,left,true)&&left==12);
 assert(Crew::OrionShot(0,next,left,false)&&left==11);
 assert(!Crew::OrionShot(.279,next,left,false)&&left==11);
 assert(Crew::OrionShot(.281,next,left,false)&&left==10);
 for(int i=1;i<=10;i++)assert(Crew::OrionShot(i,next,left,false));
 assert(!left&&!Crew::OrionShot(15,next,left,false));
 for(int remaining=0;remaining<12;remaining++){
  left=remaining;
  assert(!Crew::OrionShot(20,next,left,true)&&left==remaining);
  left=Crew::capacity[4];assert(left==12);
 }
 assert(Crew::reload(4,false)==2.2f&&Crew::reload(4,true)<Crew::reload(4,false));
 int hp=100,a=25,b=0;
 for(int i=0;i<2;++i)Crew::hurt(Crew::damage[4],hp,a,b);
 assert(hp==17);Crew::hurt(Crew::damage[4],hp,a,b);assert(!hp);
 puts("PASS Orion: capacity, cadence, empty, busy, refill values, Momentum, armor.");
}
