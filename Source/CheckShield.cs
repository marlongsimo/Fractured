using System;
using System.IO;
class CheckShield {
    static void Check(bool ok,string why) { if(!ok) throw new Exception(why); }
    static void Close(float value,float expected) {Check(Math.Abs(value-expected)<.0001f,"slow "+value+" expected "+expected);}
    static void Main() {
        var grid=new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
        var m=new CoreBreak(grid);
        Check(m.Select(2)&&!m.SelectShield(2)&&m.SelectShield(1)&&m.Total==1800,"budget");
        Check(!m.SelectShield(-1)&&!m.SelectShield(3),"invalid");
        m.Start();m.Start();
        Check(!m.SelectShield(0)&&m.Credits==0&&m.units[0].shield==25,"purchase");
        Check(m.units[1].shield==25&&m.units[2].shield==50&&m.units[5].shield==50,"bots");
        int breaks=0;
        m.ShieldHit=(id,broken)=>{if(broken)breaks++;};
        m.Hit(1,0,50,WeaponClass.Rifle);
        Check(m.units[0].shield==25,"friendly fire");
        m.Hit(3,0,25,WeaponClass.Rifle);
        Check(m.units[0].hp==200&&m.units[0].shield==0&&breaks==1,"exact break");
        Close(m.units[0].slow.Reduction(0),.14f);
        Close(m.units[0].slow.Reduction(.2625f),.07f);
        Close(m.units[0].slow.Reduction(.35f),0);
        m.Tick(.1f,false,false);
        m.Hit(3,0,25,WeaponClass.Rifle);
        Close(m.units[0].slow.Reduction(.1f),.28f);
        Check(m.units[0].hp==175&&breaks==1,"follow-up");
        m.Tick(91,false,false);m.Tick(5,false,false);
        Check(m.ShieldTier==0&&m.units[0].shield==0&&m.Credits==1100,"new round");
        m=new CoreBreak(grid);
        Check(m.SelectShield(2)&&!m.Select(2)&&m.Select(1)&&m.Total==1600,"heavy");
        m.Start();
        m.Hit(3,0,35,WeaponClass.Pistol);
        Check(m.units[0].shield==15&&m.units[0].hp==200,"partial");
        m.Hit(4,0,50,WeaponClass.Sniper);
        Check(m.units[0].shield==0&&m.units[0].hp==165,"overflow");
        Close(m.units[0].slow.Reduction(0),.225f);
        m.Hit(0,4,50,WeaponClass.Rifle);
        Check(m.units[4].hp==175 && m.units[4].shield==0,"bot overflow");
        Close(m.units[4].slow.Reduction(0),.14f);
        foreach(WeaponClass type in Enum.GetValues(typeof(WeaponClass))) {
            var a=new HitSlow(); var b=new HitSlow();
            a.Apply(type,1);b.Apply(type,1,true);
            for(int i=0;i<60;i++) Close(b.Reduction(1+i*.01f),a.Reduction(1+i*.01f)*.5f);
            b.Clear();Close(b.Reduction(1),0);
        }
        Console.WriteLine("Shield tests passed");
    }
}
