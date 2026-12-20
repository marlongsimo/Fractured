using System;
using System.IO;
using System.Numerics;

class CheckGuard
{
    static void Check(bool ok,string key) {
        if(!ok) throw new Exception(key);
    }
    static void Main() {
        var map=new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
        var m=new CoreBreak(map);
        Func<int,bool> clear=i=>true;
        Check(LyraGuard.Cast(m,clear)==0,"buy phase");
        m.SelectShield(2);
        m.Start();
        var self=m.units[0];
        m.units[1].pos=self.pos+new Vector2(8,0);
        m.units[2].pos=self.pos+new Vector2(8,.1f);
        Check(LyraGuard.Cast(m,clear)==2,"radius");
        Check(LyraGuard.Points(m,1)==25 && LyraGuard.Points(m,2)==0,"boundary");
        m.units[2].pos=self.pos;
        Check(LyraGuard.Cast(m,i=>i==1)==2 && LyraGuard.Points(m,2)==0,"visibility");
        Check(LyraGuard.Points(m,0)==25 && LyraGuard.Points(m,3)==0,"no stacking or enemies");
        int hits=0,breaks=0;
        m.ShieldHit=(id,broken)=>{hits++; if(broken) breaks++;};
        m.Hit(3,0,10,WeaponClass.Rifle);
        Check(LyraGuard.Points(m,0)==15 && self.shield==50 && self.hp==200,"temporary first");
        m.Hit(3,0,20,WeaponClass.Rifle);
        Check(LyraGuard.Points(m,0)==0 && self.shield==45 && hits==2 && breaks==0,"purchased second");
        m.Hit(3,0,50,WeaponClass.Rifle);
        Check(self.hp==195 && self.shield==0 && hits==3 && breaks==1,"overflow and single break");
        m.Tick(1,false,false);
        Check(LyraGuard.Cast(m,clear)==3,"full team");
        m.Hit(3,0,30,WeaponClass.Rifle);
        Check(self.hp==190 && hits==4 && breaks==2,"no armor overflow");
        Check(Math.Abs(self.slow.Reduction(m.Time)-.14f)<.0001f,"half slow on guard break");
        m.Tick(4.875f,false,false);
        Check(LyraGuard.Points(m,1)==25,"still active");
        m.Tick(.125f,false,false);
        Check(LyraGuard.Points(m,1)==0 && m.units[1].shield==25 && breaks==2,"silent expiry");
        m.Hit(3,1,25,WeaponClass.Rifle);
        Check(m.units[1].shield==0 && m.units[1].hp==200,"expired guard cannot absorb");
        m.Hit(3,1,250,WeaponClass.Rifle);
        self.pos=CoreBreak.Sites[0];
        m.units[2].pos=self.pos;
        m.Tick(2,true,false);
        Check(m.State==CoreBreak.Phase.Armed && LyraGuard.Cast(m,clear)==2,"armed and dead ally");
        m.Hit(3,0,250,WeaponClass.Rifle);
        Check(LyraGuard.Cast(m,clear)==0 && LyraGuard.Points(m,2)==25,"dead caster");
        m.Tick(30,false,false);
        Check(LyraGuard.Cast(m,clear)==0,"round over");
        m.Tick(4,false,false);
        m.Start();
        Check(LyraGuard.Points(m,2)==0,"no protection carried between rounds");
        Console.WriteLine("Guard checks passed.");
    }
}
