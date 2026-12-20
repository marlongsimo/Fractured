using UnityEngine;

public partial class Range2080
{
    HeroId selected;
    bool lyra=>selected==HeroId.Lyra;
    bool pulse=>selected==HeroId.Pulse;
    HeroId NextHero=>(HeroId)(((int)selected+1)%3);
    LyraDroneView drone;
    float beamUntil,feedbackUntil;
    int patient=-1,healCandidate=-1;
    string feedback;

    string HeroName(int id)=>match.units[id].hero.ToString().ToUpperInvariant();

    void ChooseHero(HeroId hero)
    {
        if(selected==hero || !weapon.SelectHero(hero)) return;
        selected=hero;
        ResetRecon();
        if(lyra && drone==null) drone=new LyraDroneView(transform,0);
        ResetDrone();
        if(!core) ResetRound();
    }

    void ResetDrone()
    {
        patient=healCandidate=-1;
        beamUntil=feedbackUntil=0;
        drone?.Show(false);
    }

    bool AllyVisible(int id)=>!Physics.Linecast(eye.transform.position,Aim(id),Geometry,QueryTriggerInteraction.Ignore);

    void Heal()
    {
        if(!Input.GetKeyDown(KeyCode.Q) || elapsed<healAt) return;
        int target=0,amount;
        if(core) {
            if(lyra) target=LyraHeal.Target(match,AllyVisible);
            amount=LyraHeal.Apply(match,target);
            health=match.units[0].hp;
        } else {
            amount=Mathf.Min(200-health,LyraHeal.Amount);
            health+=amount;
        }
        if(amount<=0) {
            if(lyra) { feedback="Kein Heilziel";feedbackUntil=elapsed+1; }
            return;
        }
        healAt=elapsed+LyraHeal.Cooldown;
        if(!lyra) return;
        patient=target;
        feedback=(patient==0?"Lyra":HeroName(patient))+"   +"+amount+" LP";
        feedbackUntil=elapsed+1.4f;
        beamUntil=elapsed+1;
        RangeFX.Sound("ping",eye.transform.position,.45f,false);
    }

    void FlyDrone()
    {
        if(!lyra) return;
        bool active=health>0 && !ended && (!core || match.Playing);
        healCandidate=active && core && match.User!=0 && elapsed>=equipAt && elapsed>=healAt
            ?LyraHeal.Target(match,AllyVisible):-1;
        drone.Show(active);
        if(!active) return;
        var head=eye.transform;
        bool transmitting=patient>=0 && elapsed<beamUntil && (!core || match.Alive(patient));
        bool folded=core && match.User==0;
        // The companion stays beyond the edge of the sight picture when idle.
        float extend=transmitting?Mathf.SmoothStep(0,1,Mathf.Min(beamUntil-elapsed,elapsed+1-beamUntil)/.2f):0;
        float offset=.51f+.085f*gait;
        Vector3 relative=new Vector3(-offset,.115f+.027f*Mathf.Sin(elapsed*3),.12f+.63f*extend);
        var delta=Vector3.Lerp(transform.rotation*relative,head.rotation*relative,extend);
        var pos=head.position+delta;
        if(Physics.SphereCast(head.position,.205f,delta.normalized,out var wall,delta.magnitude,Geometry,QueryTriggerInteraction.Ignore)) {
            if(wall.distance<.42f) { drone.Show(false);return; }
            pos=head.position+delta.normalized*(wall.distance-.01f);
        }
        Vector3? beam=null;
        if(transmitting && !folded) {
            Vector3 end=patient==0?head.position-head.up*.27f-head.right*.13f:Aim(patient);
            if(!Physics.Linecast(pos,end,Geometry,QueryTriggerInteraction.Ignore)) beam=end;
        }
        var facing=beam.HasValue?Quaternion.LookRotation(beam.Value-pos):transform.rotation;
        drone.Pose(pos,facing,elapsed,folded,beam);
    }
}
