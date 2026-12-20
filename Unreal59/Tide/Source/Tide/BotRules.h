#pragma once
#include "TideCore.h"
#include <functional>
#include <queue>
#include <utility>

// Ground lanes only. The ramps and bridge are optional shortcuts for players.
// Rebuild at decision time to account for the moving crane, gate and barriers.
namespace TideBot {
struct Point {double x,y;};
inline double distance(Point a,Point b){return std::hypot(a.x-b.x,a.y-b.y);}
inline bool heard(double speed,double range,bool firing){
 return range<(firing?3800:speed>510?1700:speed>260?850:speed>40?350:0);
}
inline bool wantsCore(int slot,int carrier,bool attack,bool planted,bool inside,bool busy,bool threat,double left){
 // Commit once channeling. The match adjudicates the human's priority.
 if(carrier>=0)return carrier==slot;
 return attack!=planted&&inside&&!busy&&(!threat||left<(planted?6:4));
}
inline int preferredGun(int hero,int round){return hero==0?2:hero==1?1:(round%3?4:3);}
inline double reaction(int difficulty){return .49-.14*std::clamp(difficulty,0,2);}
struct Grid {
 static constexpr int step=50,w=201,h=145,n=w*h;
 static int col(double x){return std::clamp(int(std::round(x/step))+w/2,0,w-1);}
 static int row(double y){return std::clamp(int(std::round(y/step))+h/2,0,h-1);}
 static int index(Point p){return col(p.x)+w*row(p.y);}
 static Point point(int i){return {(i%w-w/2)*double(step),(i/w-h/2)*double(step)};}
 std::vector<unsigned char> cost=std::vector<unsigned char>(n);
 void block(double x,double y,double dx,double dy){
  // Radius 34 plus a small steering margin.
  double a=dx/2+49,b=dy/2+49;
  for(int j=row(y-b);j<=row(y+b);++j)for(int i=col(x-a);i<=col(x+a);++i){
   int id=i+j*w;Point p=point(id);
   if(std::abs(x-p.x)<=a&&std::abs(y-p.y)<=b)cost[id]=255;
  }
 }
 explicit Grid(const Tide::Rules& rules){
  for(int i=0;i<Tide::count;++i){
   const auto& a=Tide::layout[i];const auto& r=rules.states[i];
   // A punctured panel is still a wall for a character capsule.
   if(a.is("Art")||a.is("Spawn")||a.is("Sign")||a.is("Site")||(r.broken&&!a.is("Panel")))continue;
   const double z=a.z+r.pos*(a.is("Gate")?300:a.is("Bollard")?154:0);
   if(z>=190||z+a.dz<15)continue;
   block(a.x,a.y+(a.is("Crane")?700*r.pos:0),a.dx,a.dy);
  }
  for(int i=0;i<n;++i)if(i%w==0||i%w==w-1||i<w||i>=n-w)cost[i]=255;
 }
 void avoid(Point peer){
  const int c=index(peer);
  for(int y=-2;y<=2;++y)for(int x=-2;x<=2;++x){
   int j=c+y*w+x;
   if(j>=0&&j<n&&cost[j]!=255&&distance(point(j),peer)<105)cost[j]=35;
  }
 }
 int nearest(Point p)const{
  int c=index(p);if(cost[c]!=255)return c;
  int best=-1;double d=1e9;
  for(int i=0;i<n;++i)if(cost[i]!=255){
   Point q=point(i);double s=(p.x-q.x)*(p.x-q.x)+(p.y-q.y)*(p.y-q.y);
   if(s<d){best=i;d=s;}
  }
  return best;
 }
 // A* for a destination, bounded Dijkstra for the closest reachable cover.
 template<class Accept>
 std::vector<Point> search(Point start,int dest,Accept accept,int budget)const{
  int source=nearest(start);if(source<0)return {};
  std::vector<int> scores(n,10000000),previous(n,-1);
  using Entry=std::pair<int,int>;
  std::priority_queue<Entry,std::vector<Entry>,std::greater<Entry>> queue;
  auto estimate=[dest](int i){
   if(dest<0)return 0;
   int x=std::abs(i%w-dest%w),y=std::abs(i/w-dest/w);
   return 10*std::max(x,y)+4*std::min(x,y);
  };
  scores[source]=0;queue.emplace(estimate(source),source);
  while(!queue.empty()){
   auto [f,i]=queue.top();queue.pop();
   if(f!=scores[i]+estimate(i))continue;
   if(accept(i)){
    std::vector<Point> path;
    for(int k=i;k>=0;k=previous[k])path.push_back(point(k));
    std::reverse(path.begin(),path.end());return path;
   }
   for(int y=-1;y<=1;++y)for(int x=-1;x<=1;++x){
    int j=i+x+y*w;
    if(cost[j]==255||cost[i+x]==255||cost[i+y*w]==255)continue;
    int g=scores[i]+(x&&y?14:10)+cost[j];
    if(g>=scores[j]||g>budget)continue;
    previous[j]=i;scores[j]=g;queue.emplace(g+estimate(j),j);
   }
  }
  return {};
 }
 std::vector<Point> route(Point start,Point end)const{
  int goal=nearest(end);
  return search(start,goal,[goal](int i){return i==goal;},1000000);
 }
 template<class Hidden> std::vector<Point> cover(Point start,Point threat,Hidden hidden)const{
  return search(start,-1,[&](int i){
   Point p=point(i);
   return distance(start,p)>130&&distance(p,threat)>distance(start,threat)-120&&hidden(p);
  },140);
 }
};
}
