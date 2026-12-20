#pragma once
namespace TideSurge {
struct Cycle {
 enum Stage { Ready, Recoil, Rack, Insert };
 static constexpr int Capacity=5;
 Stage Phase=Ready;
 int Count=Capacity;
 float Age=0,Rate=1;
 bool Queued=false,Credit=false;
 float Duration()const{return Phase==Recoil?.2f:Phase==Rack?16.f/30:Phase==Insert?.6f/Rate:0.f;}
 void enter(Stage S){Phase=S;Age=0;Credit=false;}
 bool fire(){
  if(Count==0||(Phase!=Ready&&Phase!=Insert))return false;
  --Count;Queued=false;enter(Recoil);return true;
 }
 bool reload(bool Fast){
  if(Count>=Capacity||Phase==Insert)return false;
  Rate=Fast?1.f/.7f:1.f;
  if(Phase==Ready)enter(Insert);else Queued=true;
  return true;
 }
 template<class Notify> void advance(float Seconds,Notify Changed){
  while(Seconds>0&&Phase!=Ready){
   float Need=Duration()-Age;
   bool End=Seconds>=Need;
   Age+=End?Need:Seconds;
   if(Phase==Insert&&!Credit&&Age>=13.f/30/Rate){++Count;Credit=true;}
   if(!End)break;
   Seconds-=Need;
   if(Phase==Recoil)enter(Rack);
   else if(Phase==Rack){
    if(!Queued)Rate=1;
    enter((Queued||Count==0)?Insert:Ready);Queued=false;
   }else enter(Count<Capacity?Insert:Ready);
   Changed(Phase,Duration());
  }
 }
};
}
