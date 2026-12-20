using System;
using System.IO;
using V = System.Numerics.Vector2;
using C = CoreBreak;

// Exercise the same match logic and JSON weapon profiles as the Unity player.
public static class CheckHeroes
{
    static readonly HarborGrid grid = new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
    static WeaponProfile[] profiles;
    const float Step = 1f/60;

    static void Check(bool ok, string description)
    {
        if(!ok) throw new Exception("Heroes: "+description);
    }
    static C Setup(HeroId hero=HeroId.Vex, int difficulty=1)
    {
        var m=new C(grid);
        m.EnableHeroes(hero,profiles,difficulty);
        m.Sight=(i,j)=>false;
        return m;
    }

    static void Teams(C m, HeroId selected)
    {
        for(int i=0;i<6;i++) {
            var expected=(HeroId)(i<3?((int)selected+i)%3:i-3);
            Check(m.units[i].hero==expected,"hero at slot "+i+" for "+selected);
            Check(m.Attacker(i)==(m.Attack==(i<3)),"side at slot "+i);
        }
    }

    static void Shop()
    {
        int[] weapons={1,0,2}, armor={2,2,1};
        foreach(HeroId selected in Enum.GetValues(typeof(HeroId))) {
            var m=Setup(selected);
            Teams(m,selected);
            var pick=(HeroId)(((int)selected+1)%3);
            m.SelectHero(pick);
            Teams(m,pick);
            Check(m.Select(2) && m.SelectShield(1),"player purchase");
            m.Start();
            m.SelectHero(selected);
            Teams(m,pick);
            Check(m.Gun==2 && m.Credits==0 && m.units[0].shield==25,"player loadout");
            for(int i=1;i<6;i++) {
                var a=m.units[i];
                int index=(int)a.hero, gun=weapons[index], tier=armor[index];
                Check(a.gun==gun && a.shield==25*tier,"first purchase "+a.hero);
                Check(a.weapon!=null && a.weapon.Profile==profiles[gun],"weapon profile "+i);
                Check(a.weapon.Ammo==profiles[gun].magazine && a.weapon.Reserve==profiles[gun].reserve,"full magazine "+i);
                int balance=1800-C.Prices[gun]-C.ShieldPrices[tier];
                Check(a.credits==balance,"purchase balance "+i);
                for(int j=1;j<i;j++) Check(a.weapon!=m.units[j].weapon,"shared magazine");
            }
        }
    }

    static void RoundTransitions()
    {
        var m=Setup(HeroId.Pulse);
        var budgets=new[]{0,1800,1800,1800,1800,1800};
        for(int round=1;round<=7;round++) {
            Check(m.State==C.Phase.Buy && m.Round==round && m.Time==0,"buy "+round);
            Check(m.Attack==(round<=6),"role switch "+round);
            Teams(m,HeroId.Pulse);
            for(int i=0;i<6;i++) {
                var a=m.units[i];
                Check(a.hp==200 && a.revealUntil<=0 && a.dashUntil<=0 && a.GuardAt(0)==0,"status reset "+i);
            }
            m.Start();
            for(int i=1;i<6;i++) {
                var a=m.units[i];
                int paid=C.Prices[a.gun]+C.ShieldPrices[a.shield/25];
                Check(a.credits>=0 && a.credits==budgets[i]-paid,"wallet "+i+" round "+round);
                budgets[i]=Math.Min(5000,a.credits+(i<3?1600:1100));
            }
            m.units[1].revealUntil=10;
            m.units[2].dashUntil=5;
            m.Hit(0,1,1000,WeaponClass.Rifle);
            Check(m.Alive(1) && m.units[1].hp==200,"friendly damage");
            for(int i=3;i<6;i++) m.Hit(0,i,1000,WeaponClass.Rifle);
            Check(m.Wins==round && m.Losses==0,"elimination score "+round);
            m.Tick(5,false);
        }
        Check(m.State==C.Phase.Complete && m.Wins==7,"match terminal state");
    }

    static void Channel()
    {
        var m=Setup();
        m.Start();
        m.units[1].pos=C.Sites[0];
        m.Tick(.25f,false);
        Check(m.User==1,"bot plant");
        m.units[0].pos=C.Sites[0];
        m.Tick(.125f,true);
        Check(m.User==0 && m.Progress==.125f,"player priority without inherited progress");
        m.Tick(.125f,false);
        Check(m.User==1 && m.Progress==.125f,"bot restarts after release");
        for(int i=0;i<16 && m.Site<0;i++) m.Tick(.125f,false);
        Check(m.Site==0 && m.State==C.Phase.Armed,"bot completes plant");
        m.units[3].pos=C.Sites[0];
        for(int i=0;i<33 && m.Playing;i++) m.Tick(.125f,false);
        Check(m.Defused && m.Losses==1,"bot completes defuse");
    }

    // A stationary one-on-one lane. Only the chosen bot and player are alive.
    // The test controls sight independently from the match's navigation grid.
    static C Lane(int shooter,int difficulty)
    {
        var m=Setup(HeroId.Vex,difficulty);
        m.Start();
        for(int i=1;i<6;i++) if(i!=shooter) m.units[i].hp=0;
        var a=m.units[shooter];
        a.plan=1000;
        a.pos=new V(5,-4);
        m.units[0].pos=new V(5,-9);
        return m;
    }

    static void Engagement(int difficulty)
    {
        const int id=3;
        var m=Lane(id,difficulty);
        var bot=m.units[id];
        bot.pos=new V(5,6);
        bot.cooldown=1000; // Keep a fixed range even during the first reload.
        var player=m.units[0];
        var weapon=bot.weapon;
        int full=weapon.Profile.magazine;
        int total=full+weapon.Reserve;
        int hits=0,misses=0,spent=0,callbacks=0;
        float firstShot=-1,previous=-1,reloadStarted=-1;
        bool reloaded=false;
        bool visible=false;
        m.Sight=(i,j)=>visible;
        m.Fired=(i,j)=>{Check(i==id && j==0 && visible,"invalid fire");callbacks++;};
        m.Missed=(i,j)=>{Check(i==id && j==0 && visible,"invalid miss");misses++;};
        player.revealUntil=15;
        m.Hear(0,20);
        for(int n=0;n<60;n++) m.Tick(Step,false);
        Check(weapon.Ammo==full && player.hp==200,"heard and marked through wall");
        visible=true;
        float exposed=m.Time;
        float minDelay=new[]{.48f,.32f,.18f}[difficulty];
        // Restore the target after each tick to observe a full reload cycle.
        for(int n=0;n<60*20 && spent<full+2;n++) {
            player.hp=200;
            int ammo=weapon.Ammo;
            bool waiting=weapon.ReloadEnd>m.Time+Step;
            m.Tick(Step,false);
            Check(m.Playing,"lane unexpectedly ended");
            int used=total-weapon.Ammo-weapon.Reserve;
            Check(used==spent || used==spent+1,"invalid ammunition change");
            if(used>spent) {
                Check(!waiting,"shot while reloading");
                if(firstShot<0) firstShot=m.Time-exposed;
                if(previous>=0)
                    Check(m.Time-previous+Step+.0001f>=weapon.Profile.Interval,"excessive fire rate");
                previous=m.Time;
            }
            spent=used;
            if(player.hp<200) {
                hits++;
                Check(player.hitAt==m.Time && bot.firedAt==m.Time,"hit timestamps");
                int amount=200-player.hp;
                Check(amount==weapon.Profile.DamageAt(15,HitZone.Body) ||
                      amount==weapon.Profile.DamageAt(15,HitZone.Head),"bot damage "+amount);
                Check(player.slow.Reduction(m.Time)>0,"hit did not slow");
            }
            if(weapon.ReloadEnd>0 && reloadStarted<0) reloadStarted=m.Time;
            if(weapon.Ammo>ammo) {
                Check(reloadStarted>=0 && m.Time-reloadStarted+.001f>=weapon.Profile.reloadSeconds,"early reload");
                reloaded=true;
            }
        }
        Check(firstShot+.0001f>=minDelay && firstShot<3,"reaction "+difficulty+" at "+firstShot);
        Check(reloaded && spent>=full+2,"bot failed to reload and resume at difficulty "+difficulty);
        Check(hits>0 && callbacks==hits && hits+misses==spent,"hit/miss accounting "+hits+"/"+misses+"/"+spent);
        visible=false;
        int remaining=weapon.Ammo+weapon.Reserve;
        for(int n=0;n<60;n++) m.Tick(Step,false);
        Check(remaining==weapon.Ammo+weapon.Reserve,"shooting after line of sight lost");
        Console.WriteLine("Lane difficulty {0}, reaction {1:F3}s, hits {2}/{3}",difficulty,firstShot,hits,spent);
    }

    static void Skills()
    {
        var m=Setup();
        m.Start();
        m.units[0].hp=85;
        m.units[1].pos=m.units[0].pos+V.UnitX*2;
        m.Sight=(i,j)=>i<3 && j<3;
        for(int i=0;i<120 && m.units[0].hp==85;i++) m.Tick(Step,false);
        Check(m.units[0].hp==85+LyraHeal.Amount,"Lyra heals nearby ally");
        for(int i=0;i<60;i++) m.Tick(Step,false);
        Check(m.units[0].hp==85+LyraHeal.Amount,"Lyra cooldown");

        m=Lane(3,1);
        m.units[3].hp=110;
        for(int i=0;i<120 && m.units[3].hp==110;i++) m.Tick(Step,false);
        Check(m.units[3].hp==175,"Vex self heal");

        m=Lane(4,1);
        m.Sight=(i,j)=>true;
        for(int i=0;i<120 && m.units[4].GuardAt(m.Time)==0;i++) m.Tick(Step,false);
        Check(m.units[4].GuardAt(m.Time)==LyraGuard.Amount && m.units[0].GuardAt(m.Time)==0,"guard team");
        int armor=m.units[4].shield;
        m.Hit(0,4,LyraGuard.Amount,WeaponClass.Rifle);
        Check(m.units[4].shield==armor && m.units[4].GuardAt(m.Time)==0,"guard before armor");

        m=Lane(5,1);
        m.Sight=(i,j)=>true;
        for(int i=0;i<120 && m.units[0].revealUntil<=m.Time;i++) m.Tick(Step,false);
        Check(m.units[0].revealUntil>m.Time && m.units[5].revealUntil<=m.Time,"Pulse scan team");
    }

    static void VexMotion()
    {
        var m=Lane(3,1);
        var vex=m.units[3];
        vex.hp=100;
        vex.plan=0;
        var start=vex.pos;
        m.Sight=(i,j)=>true;
        m.Tick(Step,false);
        float cast=vex.skillAt;
        Check(vex.skill=="Heal" && cast==m.Time && vex.hp==100,"Vex windup");
        m.Tick(19f/30f-.001f,false);
        Check(vex.hp==100 && vex.skillAt==cast,"no dose before frame 19");
        m.Tick(.002f,false);
        Check(vex.hp==165,"dose on frame 19");
        m.Tick(cast+1.199f-m.Time,false);
        Check(vex.hp==165 && vex.pos==start && vex.velocity==V.Zero && vex.firedAt<0 &&
              vex.dashUntil==0 && vex.reloadEnd==0 && vex.skillAt==cast,"locked until end of self heal");
        m.Tick(.002f,false);
        Check(vex.velocity.Length()>0 && vex.hp==165,"Vex free after 1.2 seconds");

        m=Lane(3,1);
        vex=m.units[3];
        vex.hp=100;
        m.Tick(Step,false);
        m.units[5].hp=200; // Keep the round running past the impact frame.
        m.Hit(0,3,300,WeaponClass.Rifle);
        m.Tick(1,false);
        Check(m.Playing && vex.hp==0 && !vex.healPending,"death cancels pending heal");

        m=Lane(3,1);
        vex=m.units[3];
        vex.hp=100;
        vex.dashUntil=.17f;
        m.Tick(.1f,false);
        Check(vex.skill!="Heal","heal waits for dash");
        Check(vex.weapon.Fire(m.Time,true,true) && vex.weapon.Reload(m.Time),"reload setup");
        m.Tick(.2f,false);
        Check(vex.skill!="Heal","heal waits for magazine");
        m.Tick(vex.weapon.Profile.reloadSeconds,false);
        Check(vex.skill=="Heal" && vex.reloadEnd==0,"heal after reload");
    }

    static void Tactics()
    {
        var m=Setup();
        m.Start();
        m.units[0].hp=90;
        m.Tick(Step,false);
        Check(Math.Abs(V.Distance(m.units[1].goal,m.units[0].pos)-3)<.01f,"Lyra escorts wounded ally");
        m=Lane(3,1);
        var bot=m.units[3];
        bot.facing=V.UnitY;
        bot.goal=bot.pos+V.UnitY;
        m.Sight=(i,j)=>true;
        m.Tick(Step,false);
        Check(bot.target==-1,"unseen enemy behind bot");
        m.Hear(0,20);
        m.Tick(Step,false);
        Check(bot.memory>m.Time && bot.facing.Y>.9f && bot.target==-1,"hearing without instant turn");
        for(int i=0;i<60 && bot.target<0;i++) m.Tick(Step,false);
        Check(bot.target==0 && bot.firedAt<0,"turn before shooting");
        bot.plan=0;
        var start=bot.pos;
        m.Tick(Step,false);
        Check(Math.Abs(bot.dashUntil-bot.skillAt-.17f)<.0001f,"dash duration");
        Check(bot.skill=="Dash" && bot.dashUntil>m.Time && V.Distance(start,bot.pos)>.25f,"Vex dash on route");
        for(int i=0;i<8;i++) m.Tick(Step,false);
        Check(bot.firedAt<0,"shot during dash");

        m=Lane(5,1);
        bot=m.units[5];
        bot.pos=new V(7,-2);
        var player=m.units[0];
        player.pos=new V(7,-3);
        m.Tick(.1f,false);
        Check(bot.skill=="Sensor" && bot.sensorAt==m.Time,"Pulse deploys near objective");
        player.pos+=V.UnitX*.1f;
        m.Tick(.1f,false);
        Check(player.revealUntil<=m.Time,"sensor during deployment");
        for(int j=0;j<10;j++) m.Tick(.1f,false);
        Check(player.revealUntil<=m.Time,"stationary player behind sensor");
        player.pos+=V.UnitX*.1f;
        m.Tick(.1f,false);
        Check(player.revealUntil>m.Time && bot.target<0,"sensor detects motion without direct fire");
        m.Tick(ReconRules.SensorMark+.05f,false);
        Check(player.revealUntil<=m.Time && player.hp==200,"sensor mark timeout");
    }

    static void MovementAndCover()
    {
        var m=Lane(5,1);
        var bot=m.units[5];
        bot.pos=new V(5,0);
        bot.plan=0;
        bot.abilityQ=100;
        var start=bot.pos;
        m.Tick(Step,false);
        float speed=bot.velocity.Length();
        Check(speed>0 && speed<1,"accelerate from rest");
        Check(V.Distance(bot.velocity,(bot.pos-start)/Step)<.0001f,"velocity reflects displacement");
        m.Tick(Step,false);
        Check(bot.velocity.Length()>speed && bot.velocity.Length()<1,"gradual acceleration");
        m.Tick(Step,false,false);
        Check(bot.velocity==V.Zero,"idle bot velocity");

        m=Lane(5,1);
        bot=m.units[5];
        bot.pos=new V(5,0);
        bot.abilityQ=100;
        m.units[0].pos=new V(-6,0);
        m.Hit(0,5,150,WeaponClass.Rifle);
        Check(!grid.Hidden(bot.pos,m.units[0].pos),"initially exposed");
        m.Tick(Step,false);
        Check(bot.cover>m.Time && grid.Hidden(bot.goal,m.units[0].pos),"retreat goal breaks sight");
        for(int i=0;i<75;i++) {
            m.Tick(Step,false);
            Check(grid.Free(bot.pos),"retreat stays on navigation grid");
        }
        Check(grid.Hidden(bot.pos,m.units[0].pos) && bot.velocity==V.Zero,"hold behind cover");

        m=Lane(5,1);
        bot=m.units[5];
        bot.pos=new V(7,3);
        bot.plan=0;
        start=bot.pos;
        m.Tick(Step,false);
        Check(bot.skill=="Sensor","sensor placement starts");
        for(int i=0;i<64;i++) {
            m.Tick(Step,false);
            Check(bot.pos==start && bot.velocity==V.Zero && bot.firedAt<0,"stationary sensor placement");
        }
        for(int i=0;i<5;i++) m.Tick(Step,false);
        Check(bot.pos!=start && bot.velocity.Length()>0,"resume route after sensor placement");
    }

    static void TeamSupport()
    {
        var m=Setup();
        m.Start();
        var player=m.units[0];
        var lyra=m.units[1];
        var pulse=m.units[2];
        player.pos=new V(0,-7);
        lyra.pos=new V(-3,-7);
        pulse.pos=new V(6,-7);
        m.units[3].pos=new V(0,0);
        m.Sight=(i,j)=>i<3 && j<3;
        m.Hit(3,0,45,WeaponClass.Rifle);
        Check(lyra.memory>m.Time && pulse.last==m.units[3].pos,"damage shared with team");
        m.Tick(Step,false);
        Check(player.hp==200 && lyra.skill=="Heal","medic heals under fire");
        for(int frame=0;frame<45;frame++) m.Tick(Step,false);
        Check(lyra.skill=="Heal","medic gesture not interrupted by guard");
        for(int frame=0;frame<6;frame++) m.Tick(Step,false);
        Check(lyra.skill=="Guard" && player.GuardAt(m.Time)==25,"medic protects exposed teammate");
        Check(lyra.goal.Y>player.pos.Y && V.Distance(lyra.goal,player.pos)<3,"nearest ally screens impact");
        Check(V.Distance(pulse.goal,player.pos)>3,"second helper stays on objective");
        Check(lyra.target<0 && pulse.target<0,"team report never replaces sight");
    }

    // Diagnostic only. One inactive player makes this an asymmetric smoke test,
    // not a prediction of win rates with a human player.
    static void FullMatch(int difficulty)
    {
        var m=Setup(HeroId.Vex,difficulty);
        m.Sight=null;
        int attempts=0,plants=0,defuses=0;
        m.Fired=(i,j)=>{Check((i<3)!=(j<3),"bot fired at ally");attempts++;};
        for(int n=0;n<13*125*30 && m.State!=C.Phase.Complete;n++) {
            if(m.State==C.Phase.Buy) m.Start();
            if(m.State==C.Phase.Result) {m.Tick(5,false); continue;}
            var before=m.State;
            m.Tick(1f/30,false);
            if(before==C.Phase.Live && m.State==C.Phase.Armed) plants++;
            if(m.Defused) defuses++;
        }
        Check(m.State==C.Phase.Complete && Math.Max(m.Wins,m.Losses)==7 && m.Round<=13,"match completion");
        Check(attempts>0,"no bot combat on Neo Harbor");
        Console.WriteLine("Idle player, difficulty {0}, score {1}-{2}, plants {3}, defuses {4}, fire callbacks {5}",
                          difficulty,m.Wins,m.Losses,plants,defuses,attempts);
    }

    public static void Run(WeaponProfile spark,WeaponProfile rift,WeaponProfile rifle)
    {
        profiles=new[]{spark,rift,rifle};
        Shop();
        RoundTransitions();
        Channel();
        Skills();
        VexMotion();
        Tactics();
        MovementAndCover();
        TeamSupport();
        for(int level=0;level<3;level++) {
            Engagement(level);
            FullMatch(level);
        }
        Console.WriteLine("Hero checks passed.");
    }
}
