#pragma once

// Deterministic rules shared by the world actor and standalone tests.
namespace TideMatch {
inline constexpr int Prices[]={0,900,1500,1200,1700,300,700};
inline constexpr int price(int item){return item>=0 && item<7?Prices[item]:0;}
inline constexpr int side(int round){return round<=6?0:1;}
inline constexpr int viewSlot(bool playerAlive,bool leftAlive,bool rightAlive){
 return playerAlive?2:leftAlive?1:rightAlive?3:2;
}
inline constexpr int reward(int credits,bool won){
 const int sum=credits+(won?1600:1100);
 return sum>5000?5000:sum;
}
inline constexpr int armorCost(int armor){return armor==50?700:armor==25?300:0;}
inline bool buy(int item,int& credits,int& primary,int& armor){
 if(item<0 || item>6)return false;
 const int gun=item<5?item:primary;
 const int tier=item<5?armor:(item-4)*25;
 const int shield=item>=5 && tier==armor?0:tier;
 const int balance=credits+price(primary)+armorCost(armor)-price(gun)-armorCost(shield);
 if(balance<0)return false;
 credits=balance; primary=gun; armor=shield;
 return true;
}
inline constexpr int eliminated(int attack,bool planted,int allies,int enemies){
 const int defenders=attack==0?enemies:allies;
 const int attackers=attack==0?allies:enemies;
 return !defenders?attack:(!planted&&!attackers?1-attack:-1);
}
enum class Event { NoneYet, Timeout, Detonate, Plant, Defuse };
struct Hold {
 int slot=-1,site=-1;
 double elapsed=0;
 void clear(){*this=Hold{};}
 Event advance(int user,int zone,bool planted,double dt,double left){
  if(user!=slot||zone!=site)elapsed=0;
  slot=user;site=zone;
  const double duration=planted?4.:2.;
  const double needed=duration-elapsed;
  // A hitch can cross both deadlines. Only a strictly earlier action wins.
  if(dt>=left && (slot<0||needed>=left))return planted?Event::Detonate:Event::Timeout;
  if(slot<0)return Event::NoneYet;
  elapsed+=dt;
  if(elapsed>=duration)return planted?Event::Defuse:Event::Plant;
  return Event::NoneYet;
 }
};
}
