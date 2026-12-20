using UnityEngine;

public class RelaySquad
{
    class Target
    {
        public RelayDrone drone;
        public Transform beam;
        public float fire, spawn, phase;
        public readonly HitSlow slow=new HitSlow();
        public int hp;
        public bool locked;
        public Vector3 aim;
    }
    // Left, centre and right emitters simulate distinct weapon classes.
    static readonly WeaponClass[] sources={WeaponClass.SMG,WeaponClass.Rifle,WeaponClass.Sniper};
    readonly Target[] bots=new Target[3];
    public int Score {get; private set;}
    public bool Warning {get; private set;}
    public RelaySquad()
    {
        for(int i=0;i<bots.Length;i++) {
            var d=new GameObject("Relay "+i).AddComponent<RelayDrone>();
            d.Setup();
            bots[i]=new Target{drone=d,beam=RangeFX.Spark(null,Vector3.zero,Vector3.one,Color.red).transform};
        }
    }
    static Vector3 Position(int i,float t) => new Vector3((i-1)*4.7f+.72f*Mathf.Sin(1.3f*t+i),0,.5f);

    public void Reset(bool enabled)
    {
        Score=0;
        Warning=false;
        for(int i=0;i<3;i++) {
            var b=bots[i];
            b.hp=200;
            b.fire=2.8f+((i+2)%3)*1.25f;
            b.spawn=b.phase=0;
            b.slow.Clear();
            b.locked=false;
            b.beam.gameObject.SetActive(false);
            b.drone.gameObject.SetActive(enabled);
            b.drone.transform.position=Position(i,0);
            b.drone.Face(Vector3.back*9);
            b.drone.Flash(0);
            b.drone.Illuminate(0,false);
        }
    }

    public int Tick(float t,CharacterController player,HitSlow playerSlow)
    {
        Warning=false;
        int damage=0;
        for(int i=0;i<3;i++) {
            var b=bots[i];
            b.phase+=Time.deltaTime*(1-b.slow.Reduction(t));
            if(t<b.spawn) continue;
            var d=b.drone;
            if(!d.gameObject.activeSelf) d.gameObject.SetActive(true);
            if(!b.locked) {
                d.transform.position=Position(i,b.phase);
                d.Face(player.transform.position);
                if(t>=b.fire-.8f) {
                    b.aim=player.transform.position+player.center;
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
                damage+=25;
                playerSlow.Apply(sources[i],t);
            }
        }
        return damage;
    }

    public int Hit(RelayDrone target,bool head,float t,WeaponClass source)
    {
        foreach(var b in bots) if(b.drone==target) {
            int amount=head?50:25;
            target.Flash(t+.12f);
            b.slow.Apply(source,t);
            b.hp-=amount;
            if(b.hp<=0) {
                Score++;
                b.hp=200;
                b.slow.Clear();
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
