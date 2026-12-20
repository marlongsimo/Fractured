using UnityEngine;
using V=System.Numerics.Vector2;

public class RelaySquad
{
    class Target
    {
        public RelayDrone drone;
        public Transform beam;
        public float fire, spawn;
        public HarborBrain brain;
        public readonly HitSlow slow=new HitSlow();
        public int hp;
        public bool locked;
        public Vector3 aim;
    }
    // Left, centre and right emitters simulate distinct weapon classes.
    static readonly WeaponClass[] sources={WeaponClass.SMG,WeaponClass.Rifle,WeaponClass.Sniper};
    readonly Target[] bots=new Target[3];
    public System.Action<int,Vector3> Incoming;
    public int Score {get; private set;}
    public bool Warning {get; private set;}
    public RelaySquad()
    {
        var map=new HarborGrid(Resources.Load<TextAsset>("NeoHarbor/Obstacles").text);
        for(int i=0;i<bots.Length;i++) {
            var d=new GameObject("Relay "+i).AddComponent<RelayDrone>();
            d.Setup();
            bots[i]=new Target{brain=new HarborBrain(map,i),drone=d,beam=RangeFX.Spark(null,Vector3.zero,Vector3.one,Color.red).transform};
        }
    }
    static Vector3 World(V p)=>new Vector3(p.X,0,p.Y);
    static V Flat(Vector3 p)=>new V(p.x,p.z);

    public void Hear(float time,Vector3 position,float radius)
    {
        foreach(var b in bots)
            if(b.drone.gameObject.activeSelf) b.brain.Hear(time,Flat(position),radius);
    }

    public string Status(int i)
    {
        var b=bots[i];
        if(!b.drone.gameObject.activeSelf) return "Respawn";
        if(b.locked) return "Zielt";
        switch(b.brain.State) {
            case HarborBrain.Mode.Investigate:return "Sucht";
            case HarborBrain.Mode.Flank:return "Flanke";
            case HarborBrain.Mode.Pursue:return "Verfolgt";
            case HarborBrain.Mode.Cover:return "Deckung";
            case HarborBrain.Mode.Return:return "Rückkehr";
            case HarborBrain.Mode.Hold:return "Hält Position";
            default:return "Wache";
        }
    }

    static bool CanSee(Target b, CharacterController player,float t,Vector3 point)
    {
        var delta=point-b.drone.Muzzle;
        float range=b.brain.Alert(t)?22f:7f;
        return delta.sqrMagnitude<=range*range &&
            Physics.Raycast(b.drone.Muzzle,delta.normalized,out RaycastHit seen,range,~(1<<9))
            && seen.collider==player;
    }

    public void Reset(bool enabled)
    {
        Score=0;
        Warning=false;
        for(int i=0;i<3;i++) {
            var b=bots[i];
            b.hp=200;
            b.fire=2.8f+((i+2)%3)*1.25f;
            b.spawn=0;
            b.brain.Reset();
            b.slow.Clear();
            b.locked=false;
            b.beam.gameObject.SetActive(false);
            b.drone.gameObject.SetActive(enabled);
            b.drone.transform.position=World(b.brain.Position);
            b.drone.Face(Vector3.back*9);
            b.drone.Flash(0);
            b.drone.Illuminate(0,false);
        }
    }

    public RelayDrone Drone(int i)=>bots[i].drone;

    public int Tick(float t,CharacterController player,HitSlow playerSlow,ref int guard)
    {
        Warning=false;
        int damage=0;
        for(int i=0;i<3;i++) {
            var b=bots[i];
            if(t<b.spawn) continue;
            var d=b.drone;
            if(!d.gameObject.activeSelf) {
                d.transform.position=World(b.brain.Position);
                d.gameObject.SetActive(true);
                d.Face(Vector3.back*9);
            }
            Vector3 point=player.transform.position+player.center*1.25f;
            bool visible=CanSee(b,player,t,point);
            b.brain.Step(t,Time.deltaTime,Flat(player.transform.position),visible,
                1-b.slow.Reduction(t),b.locked);
            if(!b.locked) {
                d.transform.position=World(b.brain.Position);
                if(b.brain.Alert(t)) d.Face(World(b.brain.Last));
                if(visible && b.brain.State!=HarborBrain.Mode.Cover &&
                   t>=b.fire-.8f && CanSee(b,player,t,point)) {
                    b.aim=point;
                    b.fire=t+.8f;
                    b.locked=true;
                    RangeFX.Sound("warn",d.Muzzle,.35f);
                }
            }
            d.Illuminate(t,b.locked);
            if(!b.locked) continue;
            Vector3 origin=d.Muzzle, delta=b.aim-origin;
            if(delta.sqrMagnitude<.0001f) delta=d.transform.forward*.01f;
            bool found=Physics.Raycast(origin,delta.normalized,out RaycastHit contact,60,~(1<<9));
            float length=found?Mathf.Min(contact.distance,delta.magnitude):delta.magnitude;
            b.beam.position=origin+delta.normalized*length*.5f;
            b.beam.forward=delta.normalized;
            b.beam.localScale=new Vector3(.023f,.023f,length);
            b.beam.gameObject.SetActive(t<b.fire);
            if(t<b.fire) { Warning|=found && contact.collider==player; continue; }
            b.locked=false;
            b.fire=t+3.75f;
            RangeFX.Sound("laser",origin,.65f);
            if(found && contact.collider==player) {
                Incoming?.Invoke(i,origin);
                playerSlow.Apply(sources[i],t,guard>0);
                int absorbed=Mathf.Min(25,guard);
                guard-=absorbed;
                damage+=25-absorbed;
            }
        }
        return damage;
    }

    public int Hit(RelayDrone target,int amount,float t,WeaponProfile profile,Vector3 shooter)
    {
        foreach(var b in bots) if(b.drone==target) {
            target.Flash(t+.12f);
            b.slow.Apply(profile.Class,t,false,profile.slowStrength,profile.slowSeconds);
            b.hp-=amount;
            b.brain.Hurt(t,Flat(shooter));
            if(b.brain.State==HarborBrain.Mode.Cover || b.hp<=0) {
                b.locked=false;
                b.beam.gameObject.SetActive(false);
            }
            if(b.hp<=0) {
                Score++;
                b.hp=200;
                b.slow.Clear();
                b.brain.Reset();
                b.spawn=t+1.5f;
                b.fire=b.spawn+2.2f;
                b.locked=false;
                b.beam.gameObject.SetActive(false);
                target.gameObject.SetActive(false);
            }
            return amount;
        }
        return 0;
    }
}
