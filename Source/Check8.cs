using System;
using System.IO;
using V=System.Numerics.Vector2;
class Check8 {
 static void Verify(bool pass,string message) {
   if(!pass) throw new Exception(message);
 }
 static void Tests(HarborGrid grid) {
   V spawn=new V(0,-9);
   var bot=new HarborBrain(grid,1);
   bot.Hear(.1f,spawn,2);
   Verify(!bot.Alert(.1f),"heard crouch");
   bot.Hear(.2f,spawn,6);
   Verify(!bot.Alert(.2f),"heard walk");
   bot.Hear(.3f,spawn,16);
   bot.Step(.3f,.02f,new V(12,9),false,1,false);
   Verify(bot.State==HarborBrain.Mode.Investigate && bot.Last==spawn,"lost hearing memory");
   bot.Step(4.5f,.02f,new V(12,9),false,1,false);
   Verify(!bot.Alert(4.5f),"memory timeout");
   bot.Reset();
   var behind=new V(0,8);
   Verify(grid.Hidden(bot.Position,behind),"container visibility");
   bot.Hear(0,behind,8);
   Verify(!bot.Alert(0),"wall attenuation");
   bot.Hear(.1f,behind,30);
   Verify(bot.Alert(.1f),"gunshot missing");
   bot.Reset();
   bot.Step(.1f,.1f,spawn,true,1,false);
   Verify(bot.State==HarborBrain.Mode.Pursue,"visible chase");
   for(int i=0;i<200;i++) {
     bot.Step(.2f+i/60f,1f/60,behind,false,1,false);
     Verify(bot.Last==spawn,"tracked invisible position");
     Verify(grid.Free(bot.Position),"blocked chase");
   }
   bot.Reset();
   Verify(!bot.Alert(.01f) && bot.State==HarborBrain.Mode.Guard,"reset");
 }
 static void Main(){
 System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
 var grid=new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
 Tests(grid);
 var bots=new HarborBrain[3];
 for(int i=0;i<3;i++) bots[i]=new HarborBrain(grid,i);
 var slow=new HitSlow();
 for(int tick=0;tick<360;tick++){
 float t=tick/60f;
 V p=new V(0,-9+Math.Min(.48f,t)*7-Math.Min(1,Math.Max(0,t-3))*3);
 string info=t+" "+p.Y;
 for(int j=0;j<3;j++){
 var b=bots[j];
 if(tick==16) b.Hear(t,p,16);
 if(j==1 && tick==78){b.Hurt(t,p);slow.Apply(WeaponClass.Rifle,t);}
 bool seen=V.Distance(b.Position,p)<(b.Alert(t)?22:7)&&!grid.Hidden(b.Position,p);
 b.Step(t,1f/60,p,seen,j==1?1-slow.Reduction(t):1,false);
 Verify(grid.Free(b.Position),"blocked path "+tick);
 if(tick==55) Verify(b.State==(j==1?HarborBrain.Mode.Pursue:HarborBrain.Mode.Flank),"squad split");
 if(tick==150 && j==1) Verify(b.State==HarborBrain.Mode.Cover && grid.Hidden(b.Position,p),"cover");
 if(tick==330 && j==1) Verify(b.State==HarborBrain.Mode.Pursue,"resume chase");
 info+=" "+b.Position.X+" "+b.Position.Y+" "+b.State;
 }
 if(tick%5==0) Console.WriteLine(info);
 }
 }
}
