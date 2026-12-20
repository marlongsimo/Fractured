#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstring>
#include <vector>
#include <string_view>
#include <cstdint>
namespace Tide {
struct Item {
 const char *id,*type,*model,*zone;
 double x,y,z,dx,dy,dz;
 int turn;
 bool is(std::string_view k)const{return k==type;}
 bool area(std::string_view k)const{return k==zone;}
 bool motor()const{return is("Crane")||is("Gate")||is("Bridge")||is("Bollard");}
 bool transient()const{return is("Lamp")||is("Pipe")||is("Fuse");}
 int health()const{
  return is("Panel")?100:is("Door")?135:is("Crate")?65:is("Glass")?1:is("Barrier")?110:
         is("Cargo")?260:is("Rail")?60:is("Lamp")?18:is("Pipe")?35:is("Fuse")?55:0;
 }
 int side()const{return x<0?0:1;}
};
inline const Item layout[]={
#include "TideLayout.inl"
};
inline constexpr int count=int(sizeof(layout)/sizeof(Item));
inline bool valid(int i){return i>=0&&i<count;}
inline int find(std::string_view id){for(int i=0;i<count;i++)if(layout[i].id==id)return i;return -1;}
struct State {
 std::array<unsigned char,256> tile{};
 int damage=0;
 bool broken=false,echo=false,armor=false,target=false,running=false,blocked=false;
 double pos=0,wait=0,cool=0;
 int stage(int i)const{return tile[i]>=100?3:tile[i]>=60?2:tile[i]>0?1:0;}
 template<class F> void rectangles(F emit)const{
  std::array<bool,256> used{};
  for(int y=0;y<16;y++)for(int x=0;x<16;x++){
   const int u=x+16*y,s=stage(u);
   if(used[u]||s==3)continue;
   int w=1,h=1;
   while(x+w<16&&!used[u+w]&&stage(u+w)==s)++w;
   while(y+h<16){
    int j=0;
    for(;j<w;j++)if(used[u+j+h*16]||stage(u+j+h*16)!=s)break;
    if(j<w)break;
    ++h;
   }
   for(int a=0;a<h;a++)for(int b=0;b<w;b++)used[u+b+16*a]=true;
   emit(x,y,w,h,s);
  }
 }
};
struct Rules {
 std::vector<State> states=std::vector<State>(count);
 std::array<int,10> votes{};
 std::array<int,2> credits{{100,100}};
 int round=1;
 bool planning=false;
 Rules(){votes.fill(-1);}
 int retained(std::string_view z)const{
  int n=0;
  for(int i=0;i<count;i++)if(states[i].echo&&layout[i].area(z))++n;
  return n;
 }
 bool hit(int i,int force,int x=0,int y=0){
  if(planning||!valid(i)||force<=0)return false;
  const auto& a=layout[i];auto& r=states[i];
  if(!a.health())return false;
  if(r.armor)force=std::max(1,force/2);
  bool was=r.broken;
  if(a.is("Panel")){
   if(x<0||y<0||x>=16||y>=16)return false;
   int u=x+16*y,freed=0;
   if(r.tile[u]>=100)return false;
   r.tile[u]=static_cast<unsigned char>(std::min(100,int(r.tile[u])+force));
   for(int b=-1;b<=1;b++)for(int c=-1;c<=1;c++){
    if((!b&&!c)||x+c<0||x+c>=16||y+b<0||y+b>=16)continue;
    auto& q=r.tile[u+c+16*b];
    if(q>=100)continue;
    int heat=q+(b*c==0?force*3/4:force/2);
    if(heat>=100&&freed<4&&q>=45){q=100;++freed;}
    else q=static_cast<unsigned char>(std::min(99,heat));
   }
   r.broken=was||freed>0||r.tile[u]>=100;
  }else{
   if(was)return false;
   r.damage=std::min(a.health(),r.damage+force);
   r.broken=r.damage>=a.health();
   if(r.broken&&a.transient())r.cool=a.is("Fuse")?12:a.is("Pipe")?6:20;
  }
  if(!was&&r.broken&&!a.transient()&&!a.area("Mid")&&retained(a.zone)<3)r.echo=true;
  return true;
 }
 bool disabled(int i)const{
  for(int j=0;j<count;j++)if(states[j].broken&&layout[j].is("Fuse")&&layout[j].area(layout[i].id))return true;
  return false;
 }
 bool start(int i){
  if(planning||!valid(i)||!layout[i].motor())return false;
  auto& r=states[i];
  if(r.cool>0||r.running||disabled(i))return false;
  r.target=!r.target;r.running=true;r.wait=2;return true;
 }
 template<class Occupied> void step(int i,double dt,Occupied occupied){
  if(planning||!valid(i))return;
  auto& r=states[i];
  if(r.cool>0)r.cool=std::max(0.,r.cool-dt);
  if(layout[i].transient()&&r.broken&&r.cool<=0&&!occupied(i,0.,0.)){r=State{};return;}
  if(!r.running)return;
  if(r.wait>0){r.wait=std::max(0.,r.wait-dt);return;}
  double next=r.target?std::min(1.,r.pos+dt/2.5):std::max(0.,r.pos-dt/2.5);
  r.blocked=disabled(i)||occupied(i,r.pos,next);
  if(r.blocked)return;
  r.pos=next;
  if(next==(r.target?1.:0.)){r.running=false;r.cool=15;}
 }
 int cost(int i)const{
  if(!valid(i))return 0;
  const auto& a=layout[i];const auto& r=states[i];
  if(a.area("Mid")||a.transient()||!a.health())return 0;
  if(a.is("Panel"))return r.broken?35:45;
  if(!r.broken)return 0;
  return a.is("Glass")?10:a.is("Door")?20:a.is("Cargo")?30:15;
 }
 bool vote(int slot,int i){
  if(!planning||slot<0||slot>=10||!cost(i)||layout[i].side()!=slot/5)return false;
  votes[slot]=i;return true;
 }
 int score(int i)const{return int(std::count(votes.begin(),votes.end(),i));}
 template<class Occupied> bool plan(bool swap,Occupied occupied){
  if(planning)return false;
  for(int i=0;i<count;i++){
   const auto& a=layout[i];const auto& r=states[i];
   if(a.health()&&r.broken&&(swap||!r.echo)&&occupied(i,0.,0.))return false;
   double dest=swap?0.:r.running?(r.target?0.:1.):r.pos;
   if(a.motor()&&dest!=r.pos&&occupied(i,dest,dest))return false;
  }
  for(int i=0;i<count;i++){
   auto& r=states[i];r.armor=false;
   if(!swap&&layout[i].motor()){
    bool end=r.running?!r.target:r.target;r=State{};r.target=end;r.pos=end?1:0;
   }else if(swap||!r.echo)r=State{};
  }
  planning=true;votes.fill(-1);credits.fill(100);round=swap?1:round+1;return true;
 }
 template<class Occupied> void commit(Occupied occupied){
  if(!planning)return;
  std::vector<int> list;
  for(int i=0;i<count;i++)if(cost(i)&&score(i))list.push_back(i);
  std::sort(list.begin(),list.end(),[this](int a,int b){
   return score(a)!=score(b)?score(a)>score(b):std::strcmp(layout[a].id,layout[b].id)<0;
  });
  for(int i:list){
   int& funds=credits[layout[i].side()];
   if(cost(i)>funds||occupied(i,0.,0.))continue;
   funds-=cost(i);
   if(states[i].broken)states[i]=State{};else states[i].armor=true;
  }
  votes.fill(-1);planning=false;
 }
};
}
