#include "../Source/Tide/TideCore.h"
#include <cassert>
#include <iostream>
#include <random>
using namespace Tide;
int main(){
 auto clear=[](int,double,double){return false;};
 auto jam=[](int,double,double){return true;};
 Rules r;
 int a=find("Panel751");assert(a>=0);
 for(int j=0;j<4;j++){assert(r.hit(a,25,8,7));assert(r.states[a].broken==(j==3));}
 auto snapshot=r.states[a].tile;
 assert(!r.hit(a,25,8,7)&&snapshot==r.states[a].tile);
 assert(r.plan(false,clear));r.commit(clear);assert(snapshot==r.states[a].tile);
 assert(r.plan(false,clear));assert(!r.vote(5,a)&&r.vote(0,a));r.commit(clear);assert(r.credits[0]==65&&!r.states[a].broken);
 assert(r.plan(false,clear)&&r.vote(1,a));r.commit(clear);assert(r.states[a].armor&&r.credits[0]==55);
 assert(r.plan(true,clear));r.commit(clear);
 int n=0;
 for(int pass=0;pass<4;pass++)for(int y=0;y<8;y++)for(int x:{8,7,9})if(r.hit(a,25,x,y))n++;
 assert(n==32);std::cout<<"Rift 75 x 200 cm: "<<n<<" hits\n";
 for(int i=0;i<count;i++)if(layout[i].health()&&!layout[i].transient())r.hit(i,500);
 assert(r.retained("A")==3&&r.retained("B")==3&&r.retained("Mid")==0);
 assert(!r.plan(true,jam));assert(r.plan(true,clear));r.commit(clear);
 int motors=0,breaks=0;
 for(int i=0;i<count;i++){
  const auto& t=layout[i];assert(find(t.id)==i);
  if(t.health()){++breaks;assert(r.hit(i,500)&&r.states[i].broken);if(t.transient()){r.step(i,25,jam);assert(r.states[i].broken);r.step(i,.1,clear);assert(!r.states[i].broken);}}
  if(!t.motor())continue;
  motors++;assert(r.start(i));r.step(i,2,clear);r.step(i,1,jam);assert(r.states[i].blocked&&r.states[i].pos==0);
  r.step(i,2.5,clear);assert(r.states[i].pos==1&&!r.start(i));r.step(i,15,clear);assert(r.start(i));
  r.step(i,2,clear);r.step(i,.5,clear);assert(r.plan(false,clear));assert(r.states[i].pos==1);r.commit(clear);
 }
 assert(motors==5&&breaks==111);
 assert(r.plan(true,clear));r.commit(clear);
 for(int i=0;i<count;i++)if(layout[i].is("Fuse")){
  int device=find(layout[i].zone);assert(device>=0);r.hit(i,80);assert(!r.start(device));r.step(i,13,clear);assert(r.start(device));
 }
 std::mt19937 gen(2080);
 for(int i=0;i<5000;i++){
  if(i%180==0)r.states[a]=State{};
  r.hit(a,gen()%44+1,gen()%16,gen()%16);
  std::array<int,256> mask{};auto& state=r.states[a];
  state.rectangles([&](int x,int y,int w,int h,int stage){for(int v=y;v<y+h;v++)for(int u=x;u<x+w;u++){
   int k=u+16*v;assert(state.stage(k)==stage&&mask[k]==0);mask[k]=1;
  }});
  for(int j=0;j<256;j++)assert(mask[j]==(state.stage(j)<3));
 }
 std::cout<<breaks<<" destructibles, "<<motors<<" motors, Echo, repair, power cut, occupancy, 5000 grid checks OK\n";
}
