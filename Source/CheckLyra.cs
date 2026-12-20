using System;
using System.IO;
using System.Numerics;

class CheckLyra
{
    static void Check(bool ok,string message) {
        if(!ok) throw new Exception(message);
    }

    static void Main() {
        var m=new CoreBreak(new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt")));
        var self=m.units[0];
        var first=m.units[1];
        var second=m.units[2];
        Func<int,bool> clear=id=>true;
        self.hp=80;
        Check(LyraHeal.Target(m,clear)==-1 && LyraHeal.Apply(m,0)==0,"buy phase");
        m.Start();
        Check(LyraHeal.Target(m,clear)==0,"injured self");
        first.pos=self.pos+new Vector2(12,0);
        second.pos=self.pos+new Vector2(3,4);
        first.hp=100;
        second.hp=150;
        Check(LyraHeal.Target(m,clear)==1,"lowest ally at 12 metres despite lower self HP");
        Check(LyraHeal.Target(m,id=>id!=1)==2,"blocked ally");
        Check(LyraHeal.Target(m,id=>false)==0,"self fallback");
        second.hp=100;
        Check(LyraHeal.Target(m,clear)==2,"equal HP picks nearer ally");
        first.shield=7;
        Check(LyraHeal.Apply(m,1)==65 && first.hp==165,"normal heal");
        Check(LyraHeal.Apply(m,1)==35 && first.hp==200 && first.shield==7,"capped heal leaves shield alone");
        Check(LyraHeal.Apply(m,1)==0,"full target");
        first.hp=1;
        first.pos=self.pos+new Vector2(12,.5f);
        Check(LyraHeal.Target(m,clear)==2 && LyraHeal.Apply(m,1)==0,"outside radius");
        second.hp=0;
        Check(LyraHeal.Target(m,clear)==0 && LyraHeal.Apply(m,2)==0,"no resurrection");
        Check(LyraHeal.Apply(m,0)==65 && LyraHeal.Apply(m,0)==55,"self heal");
        m.units[3].hp=50;
        Check(LyraHeal.Target(m,clear)==-1 && LyraHeal.Apply(m,3)==0 && LyraHeal.Apply(m,-1)==0,"no valid target");
        self.pos=CoreBreak.Sites[0];
        m.Tick(2,true,false);
        first.pos=self.pos;
        Check(m.State==CoreBreak.Phase.Armed && LyraHeal.Target(m,clear)==1 && LyraHeal.Apply(m,1)==65,"armed phase");
        self.hp=0;
        Check(LyraHeal.Target(m,clear)==-1 && LyraHeal.Apply(m,1)==0,"dead healer");
        self.hp=100;
        m.Tick(30,false,false);
        Check(LyraHeal.Target(m,clear)==-1 && LyraHeal.Apply(m,1)==0,"round over");
        Console.WriteLine("Lyra checks passed.");
    }
}
