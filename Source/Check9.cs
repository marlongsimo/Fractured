using System;
using System.IO;
using V=System.Numerics.Vector2;
using C=CoreBreak;
class Check9 {
 static void Check(bool v,string label) { if(!v) throw new Exception(label); }
 static void Main() {
 var grid=new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
 var m=new C(grid,false);
 Check(m.Select(2)&&!m.Select(-1),"shop");
 m.Start(); m.Start();Check(m.Credits==300 && !m.Select(1),"deduct once");
 m.units[0].pos=C.Sites[1];m.Tick(1,true,false);m.Tick(.1f,false,false);
 Check(m.Progress==0,"interrupt");
 m.Tick(2,true,false);Check(m.Site==1 && m.Clock==30,"B");
 for(int i=0;i<3;i++) m.Hit(3,i,200,WeaponClass.Rifle);
 Check(m.Playing && m.Spectate(0)==-1,"armed wipe");
 m.units[4].pos=C.Sites[1]; m.Tick(4,false);
 Check(m.Losses==1 && m.Result.Contains("Entschärft"),"defuse");
 m.Tick(4,false);Check(!m.Select(2),"budget");
 m.Start();m.Tick(91,false,false);Check(m.Losses==2,"timeout");
 m=new C(grid,false);
 for(int n=0;n<7;n++) {
  Check(m.Attack==(n<6),"side");m.Start();
  m.Hit(0,1,200,WeaponClass.Pistol);Check(m.Alive(1),"friendly");
  m.Hit(4,0,200,WeaponClass.SMG);Check(!m.Alive(0)&&m.Spectate(1)==2,"spectate");
  for(int j=3;j<6;j++) m.Hit(1,j,200,WeaponClass.Rifle);
  m.Tick(5,false);
 }
 Check(m.State==C.Phase.Complete && m.Wins==7,"match");
 m=new C(grid,false);m.Start();m.units[0].pos=C.Sites[0];m.Tick(2,true,false);m.Tick(30,false,false);
 Check(m.Wins==1 && m.Result.Contains("Detonation"),"detonate");
 m=new C(grid,false);m.ChooseSite(1);m.Tick(15,false);
 m.ChooseSite(0);Check(m.Plan==1 && m.Playing,"site locked");
 m.Sight=(a,b)=>false;
 for(int k=0;k<400 && m.State==C.Phase.Live;k++) m.Tick(.05f,false);
 Check(m.Site==1,"ally plants B");
 for(int k=0;k<400 && m.Playing;k++) m.Tick(.05f,false);
 Check(m.Losses==1 && m.Result.Contains("Entschärft"),"bot defuse");
 m=new C(grid,false);
 for(int n=0;n<6;n++) {m.Start();m.Tick(91,false,false);m.Tick(5,false);}
 m.Start();Check(!m.Attack,"player defends");
 m.units[3].pos=C.Sites[0]; m.Tick(2.1f,false);
 Check(m.Site==0,"enemy plants");
 m.units[0].pos=C.Sites[0];m.Tick(4.1f,true,false);
 Check(m.Wins==1 && m.Result.Contains("Entschärft"),"player defuses");
 m=new C(grid,false);m.Select(2);m.Start();
 for(int i=0;i<600;i++){
  float t=i/30f;
  m.units[0].pos=new V(-Math.Min(7,t*7),-9+Math.Min(7.7f,Math.Max(0,t-1)*4));
  if(i>=156 && i<252 && i%4==0 && m.Alive(0)){ int id=m.User>2?m.User:m.Alive(4)?4:m.Alive(3)?3:5; m.Hit(0,id,25,WeaponClass.Rifle); }
  m.Tick(1f/30,t>=3);
  if(i%3==0) {
   Console.Write(t+" "+m.State+" "+m.Site+" "+m.User+" "+m.Progress);
   foreach(var a in m.units)Console.Write(" "+a.pos.X+" "+a.pos.Y+" "+a.hp+" "+a.target);
   Console.WriteLine();
  }
  if(!m.Playing)break;
 }
 }
}
