#include "../Source/Tide/MatchRules.h"
#include <cassert>
#include <iostream>

int main(){
 using namespace TideMatch;
 int cash=1800,gun=0,armor=0;
 assert(buy(2,cash,gun,armor)&&cash==300&&gun==2);
 assert(!buy(6,cash,gun,armor)&&cash==300&&armor==0);
 assert(buy(5,cash,gun,armor)&&cash==0&&armor==25);
 assert(buy(1,cash,gun,armor)&&cash==600);
 assert(buy(6,cash,gun,armor)&&cash==200&&armor==50);
 assert(buy(6,cash,gun,armor)&&cash==900&&armor==0);
 assert(buy(0,cash,gun,armor)&&cash==1800&&gun==0);
 assert(!buy(-1,cash,gun,armor)&&!buy(7,cash,gun,armor));
 for(int i=0;i<5;++i){
  assert(buy(i,cash,gun,armor)&&cash==1800-price(i));
  assert(buy(i,cash,gun,armor)&&cash==1800-price(i));
 }
 assert(reward(4000,true)==5000&&reward(0,true)==1600&&reward(0,false)==1100);
 assert(viewSlot(true,true,true)==2);
 assert(viewSlot(false,true,true)==1);
 assert(viewSlot(false,false,true)==3);
 assert(viewSlot(false,false,false)==2);
 assert(viewSlot(true,false,true)==2);
 assert(side(6)==0&&side(7)==1);
 assert(eliminated(0,false,0,1)==1&&eliminated(0,true,0,1)==-1);
 assert(eliminated(1,true,1,0)==-1&&eliminated(1,true,0,2)==1);
 assert(eliminated(1,false,1,0)==0&&eliminated(0,false,1,1)==-1);

 Hold h;
 assert(h.advance(1,0,false,1.9,10)==Event::NoneYet);
 assert(h.advance(2,0,false,.3,8.1)==Event::NoneYet);
 assert(h.advance(2,1,false,1.8,7.8)==Event::NoneYet);
 assert(h.advance(-1,-1,false,.1,6)==Event::NoneYet&&h.elapsed==0);
 assert(h.advance(2,1,false,1.5,5.9)==Event::NoneYet);
 assert(h.advance(2,1,false,.6,.51)==Event::Plant);
 h.clear();
 assert(h.advance(2,1,false,2.1,2)==Event::Timeout);
 h.clear();
 assert(h.advance(7,1,true,4.1,4)==Event::Detonate);
 h.clear();
 assert(h.advance(7,1,true,4.1,4.01)==Event::Defuse);
 h.clear();
 assert(h.advance(-1,-1,true,1,.1)==Event::Detonate);
 std::cout<<"Core Break rules OK\n";
}
