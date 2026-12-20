using System;
using V=System.Numerics.Vector2;

// Pure simulation for armed squads. Matches without EnableHeroes retain the Relay rules.
public sealed partial class CoreBreak
{
    public const float SensorPlacement=1.1f;
    public const float VexDashDuration=.17f, VexHealDuration=1.2f, VexHealImpact=19f/30f;
    bool Healing(Actor a)=>a.hero==HeroId.Vex && a.skill=="Heal" && Time<a.skillAt+VexHealDuration;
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

    void UpdateSensors()
    {
        foreach(var a in units) a.speed=Math.Min(24,a.velocity.Length());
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
        // Let the free hand finish a gesture before starting another one.
        if(a.hero==HeroId.Lyra && Time-a.skillAt<(a.skill=="Heal"?.8f:.6f)) return;
        if(a.hero==HeroId.Pulse) {
            if(a.skill=="Probe" && Time-a.skillAt<.55f) return;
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
            } else if(Time>=a.abilityQ && a.target<0 && Time>=a.reloadEnd && a.hitAt<Time-.7f
                      && State==Phase.Live && Clock>12 && V.Distance(a.pos,Sites[Objective(i)])<5) {
                a.sensor=a.pos;
                a.sensorAt=Time;
                a.abilityQ=Time+ReconRules.SensorCooldown;
                Skill(a,"Sensor",i);
            }
            return;
        }

        bool lyra=a.hero==HeroId.Lyra;
        if(!lyra && (Time<a.dashUntil || Time<a.reloadEnd)) return;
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
                if(lyra) units[best].hp=Math.Min(200,units[best].hp+LyraHeal.Amount);
                else a.healPending=true;
                a.abilityQ=Time+LyraHeal.Cooldown;
                Skill(a,"Heal",best);
                return;
            }
        }
        if(!lyra || Time<a.abilityE) return;
        bool threatened=a.target>=0 || a.hitAt>=Time-.5f;
        for(int j=Team(i);!threatened && j<Team(i)+3;j++) {
            var ally=units[j];
            if(Alive(j) && ally.hitAt>=Time-1f && V.Distance(a.pos,ally.pos)<=LyraGuard.Radius &&
               Visible(i,j)) threatened=true;
        }
        if(!threatened) return;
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

    void Retreat(Actor a)
    {
        a.cooldown=Time+4;
        map.Route(a.pos,a.last,true,a.route);
        // Prefer a short route behind solid cover over crossing an entire open lane.
        if(a.route.Count>12 || (a.route.Count==0 && !map.Hidden(a.pos,a.last))) {
            V away=a.pos-a.last;
            if(away.LengthSquared()>.01f) map.Route(a.pos,a.pos+V.Normalize(away)*4,false,a.route);
        }
        float length=0;
        a.goal=a.pos;
        foreach(V point in a.route) {
            length+=V.Distance(a.goal,point);
            a.goal=point;
        }
        a.cover=Time+Math.Min(3,.8f+length/3);
        a.plan=Math.Max(a.cover,a.reloadEnd);
    }

    // One teammate screens the interacting, retreating or reloading ally.
    // Other squad members remain free to flank or finish the objective.
    bool Screen(int i,out V post)
    {
        var a=units[i];
        post=a.pos;
        if(a.hp<=100 || a.reloadEnd>Time) return false;
        int patient=-1,priority=0;
        for(int j=Team(i);j<Team(i)+3;j++) {
            var ally=units[j];
            if(j==i || !Alive(j) || V.Distance(a.pos,ally.pos)>12) continue;
            int value=j==User?3:ally.cover>Time || ally.reloadEnd>Time?2:ally.hitAt>Time-.8f?1:0;
            if(value>priority) {patient=j;priority=value;}
        }
        if(patient<0) return false;
        var friend=units[patient];
        float distance=V.DistanceSquared(a.pos,friend.pos);
        for(int j=Math.Max(1,Team(i));j<Team(i)+3;j++) {
            if(j==i || j==patient || !Alive(j) || units[j].hp<=100 || units[j].reloadEnd>Time) continue;
            float other=V.DistanceSquared(units[j].pos,friend.pos);
            if(other<distance || (other==distance && j<i)) return false;
        }
        V toward=friend.memory>Time?friend.last-friend.pos:a.memory>Time?a.last-friend.pos:a.facing;
        if(toward.LengthSquared()<.01f) toward=a.facing;
        toward=V.Normalize(toward);
        V side=new V(-toward.Y,toward.X);
        if(V.Dot(a.pos-friend.pos,side)<0) side=-side;
        V anchor=friend.pos+toward*2;
        post=anchor+side*1.5f;
        if(!map.Free(post)) post=anchor-side*1.5f;
        if(!map.Free(post)) post=anchor;
        return map.Free(post);
    }

    void Navigate(int i,float dt)
    {
        var a=units[i];
        bool approach=State==Phase.Armed?!Attacker(i):Attacker(i);
        bool urgent=approach && User<0 && (State==Phase.Armed || Clock<12);
        bool retreat=a.hp<=100 || a.reloadEnd>Time;
        if(!urgent && retreat && a.memory>Time && Time>=a.cooldown) Retreat(a);
        if(urgent && a.cover>Time) a.cover=a.plan=0;
        if(a.cover>Time && a.route.Count==0 && a.weapon.Ammo<a.weapon.Profile.magazine/2 &&
           a.weapon.Reload(Time)) {
            a.reloadEnd=a.weapon.ReloadEnd;
            a.plan=a.cover=Math.Max(a.cover,a.reloadEnd);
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
            if(!urgent && Screen(i,out V post)) goal=post;
            a.goal=goal;
            map.Route(a.pos,goal,false,a.route);
            a.plan=Time+.5f;
        }
        if(a.hero==HeroId.Vex && a.reloadEnd<=Time && a.route.Count>=3 && Time>=a.abilityE &&
            (a.target>=0 || a.cover>Time) && a.skillAt<Time-.35f) {
            a.dashUntil=Time+VexDashDuration;
            a.abilityE=Time+5;
            Skill(a,"Dash",i);
            Hear(i,16);
        }
        MoveAlongRoute(i,dt);
    }

    // Round off short grid zigzags only if the intervening footprint is walkable.
    void SmoothRoute(Actor a)
    {
        if(a.route.Count<2) return;
        int skip=-1;
        foreach(V point in a.route) {
            if(V.DistanceSquared(a.pos,point)>1.2f*1.2f) break;
            bool clear=true;
            for(int n=1;n<9;n++) {
                if(map.Free(V.Lerp(a.pos,point,n/9f))) continue;
                clear=false;
                break;
            }
            if(!clear) break;
            skip++;
        }
        for(int n=0;n<skip;n++) a.route.Dequeue();
    }

    void MoveAlongRoute(int i,float dt)
    {
        var a=units[i];
        SmoothRoute(a);
        float desired=3.35f*a.weapon.Profile.moveScale*(1-a.slow.Reduction(Time));
        if(a.cover<=Time && a.target>=0 && a.firedAt>Time-.18f) desired*=.65f;
        // Brake near the endpoint and accelerate out of idle.
        if(a.route.Count==1) desired=Math.Min(desired,(float)Math.Sqrt(24*V.Distance(a.pos,a.route.Peek())));
        a.pace+=Math.Max(-dt*17,Math.Min(dt*14,desired-a.pace));
        float dash=Math.Min(dt,Math.Max(0,a.dashUntil-Time));
        float travel=dash*24+(dt-dash)*a.pace;
        while(a.route.Count>0 && travel>0) {
            V delta=a.route.Peek()-a.pos;
            float length=delta.Length();
            if(length<=travel) {a.pos=a.route.Dequeue();travel-=length;}
            else {a.pos+=delta*(travel/length);break;}
        }
        if(a.route.Count==0) a.pace=0;
    }

    void HeroBot(int i,float dt)
    {
        var a=units[i];
        a.weapon.Advance(Time);
        a.reloadEnd=a.weapon.ReloadEnd;
        // Vex applies the dose once on frame 19, then finishes the recovery pose.
        if(a.healPending && Time>=a.skillAt+VexHealImpact) {
            a.healPending=false;
            if(Alive(i)) a.hp=Math.Min(200,a.hp+LyraHeal.Amount);
        }
        if(User==i || (Eligible(i) && User<0) || Time<a.sensorAt+SensorPlacement || Healing(a)) {
            a.pace=0;
            a.weapon.Interrupt();
            a.target=-1;
            return;
        }
        Observe(i);
        Turn(a,dt);
        Support(i);
        if(Time<a.sensorAt+SensorPlacement || Healing(a)) {
            a.pace=0;
            a.weapon.Interrupt();
            return;
        }
        FireWeapon(i);
        if(Playing) Navigate(i,dt);
    }
}
