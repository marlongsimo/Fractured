using System;
using V=System.Numerics.Vector2;

// Pure simulation for armed squads. Matches without EnableHeroes retain the Relay rules.
public sealed partial class CoreBreak
{
    WeaponProfile[] heroProfiles;
    HeroId playerHero;
    int difficulty;
    readonly int[] wallets=new int[6];
    static readonly float[] reaction={.48f,.32f,.18f};
    static readonly float[] turnSpeed={2.8f,4.2f,6f}; // radians per second
    static readonly float[] aimError={2.5f,1.35f,.7f}; // degrees

    public void EnableHeroes(HeroId selected,WeaponProfile[] profiles,int difficulty)
    {
        if(State!=Phase.Buy) return;
        if(profiles==null || profiles.Length!=Prices.Length) throw new ArgumentException("Expected Spark, Rift and Vesper72");
        foreach(var profile in profiles) profile.Validate();
        if(heroProfiles==null) for(int i=1;i<6;i++) wallets[i]=1800;
        heroProfiles=profiles;
        this.difficulty=Math.Max(0,Math.Min(2,difficulty));
        SelectHero(selected);
    }

    public void SelectHero(HeroId hero)
    {
        if(State!=Phase.Buy || heroProfiles==null) return;
        if(!Enum.IsDefined(typeof(HeroId),hero)) throw new ArgumentOutOfRangeException(nameof(hero));
        playerHero=hero;
        AssignHeroes();
    }

    void AssignHeroes()
    {
        for(int i=0;i<6;i++) {
            var a=units[i];
            a.hero=(HeroId)((i+(i<3?(int)playerHero:0))%3);
            a.facing=Attacker(i)?V.UnitY:-V.UnitY;
            a.previous=a.pos;
            a.random=(uint)(Round*4139+i*331);
            a.credits=i==0?Credits:wallets[i];
        }
    }

    void BuyHeroes()
    {
        units[0].gun=Gun;
        units[0].credits=Credits;
        for(int i=1;i<6;i++) {
            var a=units[i];
            // Lyra saves on the opener. Pulse favours range, Vex favours mobility.
            int preferred=a.hero==HeroId.Pulse?2:a.hero==HeroId.Vex?1:a.credits>=2000?1:0;
            while(preferred>0 && Prices[preferred]>a.credits) preferred--;
            a.gun=preferred;
            a.credits-=Prices[preferred];
            int tier=botArmor?2:0;
            while(ShieldPrices[tier]>a.credits) tier--;
            a.shield=tier*25;
            a.credits-=ShieldPrices[tier];
            a.weapon=new WeaponState(heroProfiles[preferred]);
        }
    }

    static int Team(int id)=>id<3?0:3;
    bool Visible(int i,int j)=>Sight!=null?Sight(i,j):!map.Hidden(units[i].pos,units[j].pos);
    static float Random01(Actor a)
    {
        uint x=a.random;
        x^=x<<13; x^=x>>17; x^=x<<5;
        a.random=x;
        return (x&0xffffff)/16777216f;
    }

    // Teammates receive a position, not permission to shoot through cover.
    void ReportContact(int i,int j,float seconds)
    {
        for(int k=Team(i);k<Team(i)+3;k++) {
            if(!Alive(k) || k==i || units[k].target>=0) continue;
            units[k].last=units[j].pos;
            units[k].memory=Math.Max(units[k].memory,Time+seconds);
        }
    }

    void Observe(int i)
    {
        var a=units[i];
        int candidate=-1;
        float best=float.MaxValue;
        for(int j=3-Team(i);j<6-Team(i);j++) {
            if(!Alive(j)) continue;
            V diff=units[j].pos-a.pos;
            float range=diff.Length();
            bool marked=units[j].revealUntil>Time;
            if(marked && a.target<0) {
                a.last=units[j].pos;
                a.memory=Time+1;
            }
            if(range>a.weapon.Profile.range || (!marked && range>2 && V.Dot(a.facing,diff)<range*.34f)) continue;
            float score=range-(j==a.target?3:0)-(j==User?10:0);
            if(score<best && Visible(i,j)) {candidate=j;best=score;}
        }
        if(a.target!=candidate) {
            a.fire=Time+reaction[difficulty];
            a.weapon.Interrupt();
            a.burstEnd=0;
        }
        a.target=candidate;
        if(candidate<0) return;
        a.memory=Time+2.5f;
        a.last=units[candidate].pos;
        ReportContact(i,candidate,1.8f);
    }

    void Turn(Actor a,float dt)
    {
        var delta=(a.memory>Time?a.last:a.route.Count>0?a.route.Peek():a.goal)-a.pos;
        if(delta.LengthSquared()<.0001f) return;
        float angle=(float)Math.Atan2(a.facing.X*delta.Y-a.facing.Y*delta.X,V.Dot(a.facing,delta));
        float max=turnSpeed[difficulty]*dt;
        angle=Math.Max(-max,Math.Min(max,angle));
        a.facing=V.Normalize(a.facing*(float)Math.Cos(angle)+new V(-a.facing.Y,a.facing.X)*(float)Math.Sin(angle));
    }

    void FireWeapon(int i)
    {
        var a=units[i];
        var weapon=a.weapon;
        var p=weapon.Profile;
        if(a.target<0 || Time<a.fire || Time<a.dashUntil || !weapon.CanShoot) return;
        var delta=units[a.target].pos-a.pos;
        float distance=delta.Length();
        if(distance>.01f && V.Dot(a.facing,delta)<distance*.998f) return;
        if(a.burstEnd==0) a.burstEnd=Time+.45f+.12f*difficulty;
        if(Time>=a.burstEnd) {
            a.fire=Time+.42f-.1f*difficulty;
            a.burstEnd=0;
            weapon.Interrupt();
            return;
        }
        if(!weapon.Fire(Time,true,true)) return;
        a.firedAt=Time;
        Hear(i,30);
        float cone=p.Cone(1,a.speed,true,Math.Min(5,weapon.PatternIndex))+aimError[difficulty];
        // Angular aim error plus a small breathing/hand offset even at point blank.
        float sigma=.12f-.02f*difficulty+distance*cone*(float)Math.PI/360;
        float radius=sigma*(float)Math.Sqrt(-2*Math.Log(Math.Max(.000001f,Random01(a))));
        float angle=Random01(a)*2*(float)Math.PI;
        float lateral=a.facing.X*delta.Y-a.facing.Y*delta.X;
        var error=new V(lateral+radius*(float)Math.Cos(angle),radius*(float)Math.Sin(angle));
        if(error.LengthSquared()>.37f*.37f) Missed?.Invoke(i,a.target);
        else {
            var zone=error.Y>.24f?HitZone.Head:HitZone.Body;
            Fired?.Invoke(i,a.target);
            Hit(i,a.target,p.DamageAt(distance,zone),p.Class,p.slowStrength,p.slowSeconds);
        }
        if(weapon.Ammo==0) weapon.Reload(Time);
        a.reloadEnd=weapon.ReloadEnd;
    }

    void UpdateSensors(float dt)
    {
        foreach(var a in units) {
            a.speed=dt>0?Math.Min(24,V.Distance(a.pos,a.previous)/dt):0;
            a.previous=a.pos;
        }
        for(int i=1;i<6;i++) {
            var a=units[i];
            float age=Time-a.sensorAt;
            if(!Alive(i) || age<ReconRules.Deploy || age>=ReconRules.Lifetime) continue;
            for(int j=3-Team(i);j<6-Team(i);j++) {
                if(!Alive(j)) continue;
                var enemy=units[j];
                if(ReconRules.Detect(false,age,V.Distance(a.sensor,enemy.pos),enemy.speed,
                    !map.Hidden(a.sensor,enemy.pos)))
                    enemy.revealUntil=ReconRules.Mark(Time,enemy.revealUntil,false);
            }
        }
    }

    void Skill(Actor a,string name,int target)
    {
        a.skill=name;
        a.skillAt=Time;
        a.skillTarget=target;
    }

    void Support(int i)
    {
        var a=units[i];
        if(a.hero==HeroId.Pulse) {
            if(Time>=a.abilityE && a.target>=0 && V.Distance(a.pos,a.last)<=ReconRules.Range) {
                for(int j=3-Team(i);j<6-Team(i);j++) {
                    if(!Alive(j)) continue;
                    var enemy=units[j];
                    if(ReconRules.Detect(true,0,V.Distance(a.last,enemy.pos),0,
                        j==a.target || (Visible(i,j) && !map.Hidden(a.last,enemy.pos))))
                        enemy.revealUntil=ReconRules.Mark(Time,enemy.revealUntil,true);
                }
                a.abilityE=Time+ReconRules.ProbeCooldown;
                Skill(a,"Probe",a.target);
            } else if(Time>=a.abilityQ && V.Distance(a.pos,Sites[Objective(i)])<5) {
                a.sensor=a.pos;
                a.sensorAt=Time;
                a.abilityQ=Time+ReconRules.SensorCooldown;
                Skill(a,"Sensor",i);
            }
            return;
        }

        bool lyra=a.hero==HeroId.Lyra;
        if(Time>=a.abilityQ) {
            int best=-1;
            float bestRange=LyraHeal.Radius;
            if(lyra) for(int j=Team(i);j<Team(i)+3;j++) {
                if(j==i || !Alive(j) || units[j].hp>=200) continue;
                float range=V.Distance(a.pos,units[j].pos);
                if(range>LyraHeal.Radius || !Visible(i,j)) continue;
                if(best<0 || units[j].hp<units[best].hp ||
                   (units[j].hp==units[best].hp && range<bestRange)) {
                    best=j;
                    bestRange=range;
                }
            }
            if(best<0 && a.hp<=200-LyraHeal.Amount) best=i;
            if(best>=0) {
                units[best].hp=Math.Min(200,units[best].hp+LyraHeal.Amount);
                a.abilityQ=Time+LyraHeal.Cooldown;
                Skill(a,"Heal",best);
                return;
            }
        }
        if(!lyra || Time<a.abilityE || (a.target<0 && a.hitAt<Time-.5f)) return;
        for(int j=Team(i);j<Team(i)+3;j++) {
            if(!Alive(j)) continue;
            var ally=units[j];
            if(j!=i && (V.Distance(a.pos,ally.pos)>LyraGuard.Radius || !Visible(i,j))) continue;
            ally.guard=LyraGuard.Amount;
            ally.guardUntil=Time+LyraGuard.Duration;
        }
        a.abilityE=Time+LyraGuard.Cooldown;
        Skill(a,"Guard",i);
    }

    void Navigate(int i,float dt)
    {
        var a=units[i];
        bool approach=State==Phase.Armed?!Attacker(i):Attacker(i);
        bool urgent=approach && (State==Phase.Armed || Clock<12);
        bool retreat=a.hp<=100 || a.reloadEnd>Time;
        if(!urgent && retreat && a.memory>Time && Time>=a.cooldown) {
            a.cooldown=Time+4;
            a.cover=Time+1.6f;
            a.plan=a.cover;
            map.Route(a.pos,a.last,true,a.route);
            // Without nearby solid cover retreat away from the contact.
            if(a.route.Count==0 && !map.Hidden(a.pos,a.last)) {
                V away=a.pos-a.last;
                if(away.LengthSquared()>.01f) map.Route(a.pos,a.pos+V.Normalize(away)*4,false,a.route);
            }
            if(a.route.Count>0) a.goal=a.route.Peek();
        }
        if(Time>=a.plan) {
            V site=Sites[Objective(i)];
            V goal=site;
            if(!urgent && (!approach || User>=0)) {
                goal+=new V((i%3-1)*1.5f,Attacker(i)?-2:2);
                if(a.memory>Time) {
                    var offset=a.last-a.pos;
                    if(offset.LengthSquared()>.01f) {
                        var dir=V.Normalize(offset);
                        float separation=a.hero==HeroId.Vex?3:a.hero==HeroId.Lyra?7:5;
                        goal=a.last-dir*separation;
                        if(a.hero==HeroId.Vex) goal+=new V(-dir.Y,dir.X)*3;
                    }
                }
            } else if(!urgent && a.hero==HeroId.Vex && Time<2.5f)
                goal+=new V(site.X<0?-3:3,Attacker(i)?-1:1);
            // Escort a wounded teammate unless the objective needs immediate attention.
            if(!urgent && a.hero==HeroId.Lyra && a.target<0) {
                int weakest=200;
                for(int j=Team(i);j<Team(i)+3;j++) {
                    if(j==i || !Alive(j) || units[j].hp>=weakest) continue;
                    V offset=units[j].pos-a.pos;
                    if(offset.LengthSquared()>16*16) continue;
                    weakest=units[j].hp;
                    goal=offset.LengthSquared()>9?units[j].pos-V.Normalize(offset)*3:a.pos;
                }
            }
            a.goal=goal;
            map.Route(a.pos,goal,false,a.route);
            a.plan=Time+.5f;
        }
        if(a.hero==HeroId.Vex && a.route.Count>=3 && Time>=a.abilityE &&
            (a.target>=0 || a.cover>Time) && a.skillAt<Time-.35f) {
            a.dashUntil=Time+.16f;
            a.abilityE=Time+5;
            Skill(a,"Dash",i);
            Hear(i,16);
        }
        float travel=dt*(a.dashUntil>Time?24:3.35f*a.weapon.Profile.moveScale*(1-a.slow.Reduction(Time)));
        while(a.route.Count>0 && travel>0) {
            V delta=a.route.Peek()-a.pos;
            float length=delta.Length();
            if(length<=travel) {a.pos=a.route.Dequeue();travel-=length;}
            else {a.pos+=delta*(travel/length);break;}
        }
    }

    void HeroBot(int i,float dt)
    {
        var a=units[i];
        a.weapon.Advance(Time);
        a.reloadEnd=a.weapon.ReloadEnd;
        if(User==i || (Eligible(i) && User<0)) {
            a.weapon.Interrupt();
            a.target=-1;
            return;
        }
        Observe(i);
        Turn(a,dt);
        Support(i);
        FireWeapon(i);
        if(Playing) Navigate(i,dt);
    }
}
