using System;
using System.IO;
class CheckCoreEdges {
    static CoreBreak Setup(){
        var m=new CoreBreak(new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt")));
        m.Sight=(a,b)=>false;
        m.Start();
        return m;
    }
    static bool Plant(bool join){
        var m=Setup();
        m.units[2].pos=CoreBreak.Sites[0];
        for(int i=0;i<19;i++) m.Tick(.1f,false,true);
        if(m.User!=2 || Math.Abs(m.Progress-1.9f)>.001) throw new Exception("Plant setup");
        if(join) m.units[1].pos=CoreBreak.Sites[0];
        m.Tick(.1f,false,true);
        Console.WriteLine("Plant join={0}, state={1}, user={2}, progress={3}",join,m.State,m.User,m.Progress);
        return m.State==CoreBreak.Phase.Armed;
    }
    static bool Defuse(bool split){
        var m=Setup();
        m.units[0].pos=CoreBreak.Sites[0];
        m.Tick(2,true,false);
        m.Tick(25.99f,false,false);
        m.units[3].pos=CoreBreak.Sites[0];
        for(int i=0;i<399;i++) m.Tick(.01f,false,true);
        Console.WriteLine("Before defuse: user={0}, progress={1}, remaining={2}",m.User,m.Progress,m.Clock);
        if(m.User!=3 || Math.Abs(m.Progress-3.99f)>.001 || Math.Abs(m.Clock-.02f)>.001) throw new Exception("Defuse setup");
        if(split){m.Tick(.0165f,false,true); m.Tick(.0165f,false,true);}
        else m.Tick(.033f,false,true);
        Console.WriteLine("Defuse split={0}, state={1}, result={2}",split,m.State,m.Result);
        return m.Defused;
    }
    static void CheckPlantDeadline(float remaining,bool hold,bool success) {
        var m=Setup();
        m.units[0].pos=CoreBreak.Sites[0];
        m.Tick(1.875f,true,false);
        m.Clock=remaining;
        m.Tick(.25f,hold,false);
        if(m.State!=(success?CoreBreak.Phase.Armed:CoreBreak.Phase.Result))
            throw new Exception("Plant deadline or release");
    }
    static void CheckDefuseOwner() {
        var m=Setup();
        m.units[0].pos=CoreBreak.Sites[0];
        m.Tick(2,true,false);
        m.units[4].pos=CoreBreak.Sites[0];
        m.Tick(.25f,false,true);
        m.units[3].pos=CoreBreak.Sites[0];
        m.Tick(.25f,false,true);
        if(m.User!=4 || m.Progress!=.5f) throw new Exception("Defuse interrupted");
        m.Hit(0,4,250,WeaponClass.Rifle);
        m.Tick(.125f,false,true);
        if(m.User!=3 || m.Progress!=.125f) throw new Exception("Invalid user handover");
    }
    static void CheckPlayerRelease() {
        var m=Setup();
        m.units[0].pos=CoreBreak.Sites[0];
        m.Tick(.25f,true,true);
        m.Tick(.125f,false,true);
        if(m.User!=-1 || m.Progress!=0) throw new Exception("Player resumed without input");
        m.Tick(.25f,true,true);
        m.units[1].pos=CoreBreak.Sites[0];
        m.Tick(.125f,false,true);
        if(m.User!=1 || m.Progress!=.125f) throw new Exception("Bot inherited player progress");
    }
    static int Main() {
        CheckPlayerRelease();
        CheckPlantDeadline(.1875f,true,true);
        CheckPlantDeadline(.125f,true,false);
        CheckPlantDeadline(.0625f,true,false);
        CheckPlantDeadline(.1875f,false,false);
        CheckDefuseOwner();
        bool a=Plant(false), b=Plant(true), c=Defuse(true), d=Defuse(false);
        if(!a || !c) throw new Exception("Control failed");
        return b && d ? 0 : 1;
    }
}
