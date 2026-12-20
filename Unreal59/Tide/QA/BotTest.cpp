#include "../Source/Tide/BotRules.h"
#include <cassert>
#include <iostream>
using namespace TideBot;
int main(){
 int routes=0;
 for(int mask=0;mask<32;++mask){
  Tide::Rules rules;
  for(int i=0;i<Tide::count;++i){
   const auto& a=Tide::layout[i];auto& r=rules.states[i];
   if(a.health()&&(mask&4))r.broken=true;
   if((a.is("Crane")&&(mask&1))||(a.is("Gate")&&(mask&2))||
      (a.is("Bollard")&&(mask&(a.y<0?8:16))))r.pos=1;
  }
  Grid g(rules);
  for(int side:{-1,1}){
   auto flank=g.route({200,0},{1400,2400.*side});
   assert(!flank.empty()&&flank.back().y==2400*side);
   for(int wing:{-1,1}){
    auto ring=g.route({1400,-2400.*side},{1400.+wing*130,2400.*side});
    assert(!ring.empty()&&distance(ring.back(),{1400,2400.*side})<350);
   }
  }
  for(const auto& a:Tide::layout)if(a.is("Spawn")){
   Point from{a.x,a.y};
   for(Point to:{Point{1400,-2400},Point{1400,2400},Point{0,0}}){
    auto path=g.route(from,to);
    if(path.empty()){std::cerr<<mask<<" "<<a.id<<" "<<to.y<<" unreachable\n";return 1;}
    assert(distance(path.front(),from)==0&&distance(path.back(),to)==0);
    for(size_t k=1;k<path.size();++k){
     int i=Grid::index(path[k-1]),j=Grid::index(path[k]);
     assert(distance(path[k-1],path[k])<71&&g.cost[j]<255);
     assert(g.cost[i/Grid::w*Grid::w+j%Grid::w]<255&&g.cost[j/Grid::w*Grid::w+i%Grid::w]<255);
    }
    ++routes;
   }
  }
 }
 Grid g(Tide::Rules{});
 g.avoid({-4600,150});
 auto path=g.cover({-4600,0},{-4600,-400},[](Point p){return p.y>=250;});
 assert(!path.empty()&&path.back().y>=250);
 assert(heard(650,1200,false)&&!heard(400,1200,false)&&heard(0,2000,true)&&!heard(0,100,false));
 assert(wantsCore(1,-1,true,false,true,false,false,20));
 assert(!wantsCore(1,-1,true,true,true,false,false,20));
 assert(!wantsCore(6,-1,false,false,true,false,false,20));
 assert(!wantsCore(6,-1,false,true,false,false,false,20));
 assert(!wantsCore(6,-1,false,true,true,true,false,20));
 assert(!wantsCore(6,-1,false,true,true,false,true,20));
 assert(wantsCore(6,-1,false,true,true,false,true,5));
 assert(wantsCore(6,6,false,true,true,false,true,20));
 assert(!wantsCore(6,7,false,true,true,false,false,20));
 assert(preferredGun(0,1)==2&&preferredGun(1,1)==1&&preferredGun(2,1)==4&&preferredGun(2,3)==3);
 assert(reaction(0)>reaction(1)&&reaction(1)>reaction(2)&&reaction(2)>.15);
 std::cout<<routes<<" spawn routes + flank and retake paths, cover, hearing, core, loadout and reaction OK\n";
}
