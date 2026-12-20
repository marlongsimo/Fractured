using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

// Pure match simulation. Actor 0 is the player, actors 1 and 2 are allies.
public sealed partial class CoreBreak
{
    public enum Phase { Buy, Live, Armed, Result, Complete }
    public static readonly V[] Sites={new V(-7,0),new V(7,0)};
    public static readonly string[] Names={"SPARK","RIFT","VESPER 72"};
    public static readonly int[] Prices={0,900,1500};
    public static readonly int[] ShieldPrices={0,300,700};
    public int ShieldTier {get; private set;}
    public int Total=>Prices[Gun]+ShieldPrices[ShieldTier];
    public Action<int,bool> ShieldHit;
    public const float Radius=1.65f;
    public const float Plant=2, Defuse=4;
    public class Actor {
        public V pos, goal, last, facing, velocity;
        public HeroId hero;
        public int gun,credits,skillTarget=-1;
        public WeaponState weapon;
        public string skill="";
        public float reloadEnd,firedAt=-100,hitAt=-100,dashUntil,revealUntil,skillAt=-100;
        internal float abilityE,abilityQ,sensorAt=-100,speed,burstEnd,pace;
        internal V sensor,previous;
        internal bool healPending;
        internal uint random;
        public float fire, plan, cover, cooldown, memory;
        public int shield,hp=200, target=-1;
        // The temporary layer expires on the match clock, independently of purchased armor.
        internal int guard;
        internal float guardUntil;
        internal int GuardAt(float time)=>time<guardUntil?guard:0;
        public readonly HitSlow slow=new HitSlow();
        public readonly Queue<V> route=new Queue<V>();
    }
    readonly HarborGrid map;
    public readonly Actor[] units=new Actor[6];
    public Phase State { get; private set; }
    public bool Defused {get;private set;}
    public int Wins, Losses, Credits=1800, Gun, Site=-1, User=-1;
    public float Clock, Time, Progress;
    public string Result="";
    public int Round=>Wins+Losses+(Playing || State==Phase.Buy?1:0);
    public bool Playing=>State==Phase.Live || State==Phase.Armed;
    public int Plan { get; private set; }
    public bool Attack {get; private set;}
    public bool Attacker(int i)=>(i<3)==Attack;
    public bool Alive(int i)=>i>=0 && i<6 && units[i].hp>0;
    public int Count(int first) {
        int n=0;
        for(int i=first;i<first+3;i++) if(Alive(i)) n++;
        return n;
    }
    public Func<int,int,bool> Sight;
    public Action<int,int> Fired, Missed;
    readonly bool botArmor;
    public CoreBreak(HarborGrid grid,bool botArmor=true) {
        this.botArmor=botArmor;
        map=grid;
        Begin();
    }
    void Begin() {
        Attack=Wins+Losses<6;
        Defused=false; State=Phase.Buy;
        Plan=(Wins+Losses)%2;
        Clock=15; Gun=ShieldTier=0; Time=Progress=0; User=Site=-1; Result="";
        for(int i=0;i<6;i++) {
            int lane=i%3;
            float x=lane==1?-5:lane==2?5:0;
            units[i]=new Actor{pos=new V(x,Attacker(i)?-9:9),fire=1.7f+.38f*lane};
        }
        if(heroProfiles!=null) AssignHeroes();
    }
    public void ChooseSite(int site) {
        if(State==Phase.Buy && Attack && (site==0 || site==1)) Plan=site;
    }
    public bool Select(int gun) {
        if(State!=Phase.Buy || gun<0 || gun>=Prices.Length || Prices[gun]+ShieldPrices[ShieldTier]>Credits) return false;
        Gun=gun;
        units[0].gun=gun;
        return true;
    }
    public bool SelectShield(int tier) {
        if(State!=Phase.Buy || tier<0 || tier>2 || ShieldPrices[tier]+Prices[Gun]>Credits) return false;
        ShieldTier=tier;
        return true;
    }
    public void Start() {
        if(State!=Phase.Buy) return;
        Credits-=Total;
        units[0].shield=ShieldTier*25;
        if(heroProfiles!=null) BuyHeroes();
        else for(int i=1;i<6;i++) units[i].shield=botArmor?25*(i%3):0;
        State=Phase.Live;
        Clock=90;
    }
    void End(bool attackers,string reason) {
        bool won=attackers==Attack;
        if(won) Wins++; else Losses++;
        Credits=Math.Min(5000,Credits+(won?1600:1100));
        if(heroProfiles!=null)
            for(int i=1;i<6;i++) wallets[i]=Math.Min(5000,units[i].credits+((i<3)==won?1600:1100));
        foreach(var actor in units) actor.velocity=V.Zero;
        Result=(won?"Rundensieg":"Rundenverlust")+"  /  "+reason;
        State=Math.Max(Wins,Losses)>=7?Phase.Complete:Phase.Result;
        Clock=4;
        User=-1; Progress=0;
    }
    public int Spectate(int current) {
        for(int i=1;i<=2;i++) {
            int id=(Math.Max(0,current)+i-1)%2+1;
            if(Alive(id)) return id;
        }
        return -1;
    }
    public int Near(int i) {
        for(int k=0;k<2;k++)
            if(V.Distance(units[i].pos,Sites[k])<=Radius) return k;
        return -1;
    }
    public bool Eligible(int i) {
        if(!Alive(i) || (i>0 && Healing(units[i]))) return false;
        return State==Phase.Live ? Attacker(i)&&Near(i)>=0 :
            State==Phase.Armed && !Attacker(i) && Near(i)==Site;
    }
    public void Hear(int source,float radius) {
        if(!Playing || !Alive(source)) return;
        for(int i=1;i<6;i++) {
            if(!Alive(i) || (i<3)==(source<3)) continue;
            var u=units[i]; V p=units[source].pos;
            if(V.Distance(p,u.pos)>radius*(map.Hidden(p,u.pos)?.58f:1f)) continue;
            u.last=p;u.memory=Time+3;
        }
    }
    public void Hit(int from,int to,int amount,WeaponClass type,float strength=-1,float seconds=0) {
        if(!Playing || !Alive(from) || !Alive(to) || (from<3)==(to<3) || amount<=0) return;
        var a=units[to];
        int temporary=Math.Min(a.GuardAt(Time),amount);
        a.guard-=temporary;
        int purchased=Math.Min(a.shield,amount-temporary);
        a.shield-=purchased;
        int absorbed=temporary+purchased;
        a.hp=Math.Max(0,a.hp-(amount-absorbed));
        a.slow.Apply(type,Time,absorbed>0,strength,seconds);
        if(absorbed>0) ShieldHit?.Invoke(to,a.shield==0 && a.GuardAt(Time)==0);
        a.hitAt=Time;
        a.last=units[from].pos; a.memory=Time+4;
        if(heroProfiles!=null) {
            if(a.hp==0) { a.velocity=V.Zero; a.healPending=false; }
            else ReportContact(to,from,1.8f);
        }
        if(heroProfiles==null && to!=0 && a.hp>0 && a.hp<=100 && Time>a.cooldown && State==Phase.Live && !Eligible(to)) {
            a.cover=Time+1.6f;
            a.cooldown=Time+5;
            map.Route(a.pos,a.last,true,a.route);
            a.plan=a.cover;
        }
        Resolve();
    }
    void Resolve() {
        if(Count(Attack?3:0)==0) End(true,"Verteidigung ausgeschaltet");
        else if(State==Phase.Live && Count(Attack?0:3)==0) End(false,"Angriff ausgeschaltet");
    }
    int Objective(int i) {
        if(Site>=0) return Site;
        if(Attacker(i)) return Plan;
        return i%3==2?1:0;
    }
    void Bot(int i,float dt) {
        if(heroProfiles!=null) { HeroBot(i,dt); return; }
        var a=units[i];
        float best=22; a.target=-1;
        for(int j=i<3?3:0;j<(i<3?6:3);j++) {
            if(!Alive(j)) continue;
            var p=units[j].pos;
            float range=V.Distance(p,a.pos);
            if(range>=best || !(Sight!=null?Sight(i,j):!map.Hidden(a.pos,p))) continue;
            best=range;a.target=j;
        }
        if(a.target>=0) {
            a.last=units[a.target].pos;a.memory=Time+3;
            if(Time>=a.fire && User!=i) {
                a.fire=Time+1.18f+.13f*(i%3);
                Fired?.Invoke(i,a.target);
                Hear(i,24);
                Hit(i,a.target,25,i%3==0?WeaponClass.Rifle:i%3==1?WeaponClass.SMG:WeaponClass.Sniper);
                if(!Playing) return;
            }
        }
        if(User==i || (Eligible(i) && User<0)) return;
        if(Time>=a.plan) {
            int k=Objective(i);
            V goal=Sites[k];
            bool goCore=(State==Phase.Armed?!Attacker(i):Attacker(i)) && User<0;
            if(!goCore) {
                goal+=new V((i%3-1)*1.5f,Attacker(i)?-2:2);
                if(a.memory>Time && V.Distance(a.pos,a.last)>4)
                    goal=a.last+new V(i%3==1?-2:2,0);
            } else if(State==Phase.Live && i%3==2 && Time<3.5f)
                goal+=new V(k==0?-2:2,-1);
            a.goal=goal;
            map.Route(a.pos,goal,false,a.route);
            a.plan=Time+.5f;
        }
        float travel=dt*3.35f*(1-a.slow.Reduction(Time));
        while(a.route.Count>0 && travel>0) {
            var diff=a.route.Peek()-a.pos;
            float len=diff.Length();
            if(len<=travel) {a.pos=a.route.Dequeue();travel-=len;}
            else {a.pos+=diff*(travel/len);break;}
        }
    }
    int channelSite=-1;
    public void Tick(float dt,bool interact,bool bots=true) {
        if(State==Phase.Complete) return;
        float remaining=Clock;
        Clock-=dt;
        if(State==Phase.Buy) {if(Clock<=0) Start();return;}
        if(State==Phase.Result) {if(Clock<=0) Begin();return;}
        Time+=dt;
        // A bot may not move into the ring or shoot after the round deadline.
        if(heroProfiles!=null) {
            var player=units[0];
            player.velocity=Alive(0) && dt>0?(player.pos-player.previous)/dt:V.Zero;
            player.previous=player.pos;
            if(Clock>0 && bots) UpdateSensors();
        }
        for(int i=1;i<6 && Playing;i++) {
            var a=units[i];
            V start=a.pos;
            if(bots && Clock>0 && Alive(i)) Bot(i,dt);
            a.velocity=Playing && dt>0?(a.pos-start)/dt:V.Zero;
        }
        if(!Playing) return;
        int next=interact && Eligible(0)?0:-1;
        if(next<0 && bots) {
            // A second bot arriving in the ring should not restart an active channel.
            if(User>0 && Eligible(User)) next=User;
            else for(int i=1;i<6;i++) if(Eligible(i)) {next=i;break;}
        }
        int place=next>=0?Near(next):-1;
        if(next!=User || place!=channelSite) Progress=0;
        User=next;channelSite=place;
        // Both events can fall in the same frame. The clock wins an exact tie.
        float needed=(State==Phase.Live?Plant:Defuse)-Progress;
        if(Clock<=0 && (User<0 || needed>=remaining)) {
            if(State==Phase.Armed) End(true,"Detonation"); else End(false,"Zeit abgelaufen");
            return;
        }
        if(User<0) return;
        Progress+=dt;
        if(State==Phase.Live && Progress>=Plant) {
            Site=place;State=Phase.Armed;Clock=30;Progress=0;User=-1;
            foreach(var u in units) {u.plan=0;u.route.Clear();}
        } else if(State==Phase.Armed && Progress>=Defuse) {
            Defused=true;
            End(false,"Entschärft");
        }
    }
}
