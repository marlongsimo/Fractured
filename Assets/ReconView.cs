using UnityEngine;

public partial class Range2080
{
    PulseGearView gear;
    Vector3 sensor,launch,direction,impact;
    float placed,fired,arrive,waveAt,nextSample,lastSample;
    readonly float[] marked=new float[3];
    readonly Vector3[] lastSeen=new Vector3[3];
    readonly bool[] tracked=new bool[3];
    bool flying;
    int practiceGuard;
    float practiceGuardEnd;
    int Protection=>core?LyraGuard.Points(match,0):elapsed<practiceGuardEnd?practiceGuard:0;

    void Protect()
    {
        int count=1;
        if(core) count=LyraGuard.Cast(match,AllyVisible);
        else {
            practiceGuard=LyraGuard.Amount;
            practiceGuardEnd=elapsed+LyraGuard.Duration;
        }
        if(count==0) return;
        ready=elapsed+LyraGuard.Cooldown;
        feedback=count==1?"Schutz aktiv":count+" im Schutzimpuls";
        feedbackUntil=elapsed+1.25f;
        RangeFX.Sound("shield_equip",eye.transform.position,.67f,false);
    }

    void ResetRecon()
    {
        placed=waveAt=-100;
        nextSample=lastSample=0;
        flying=false;
        for(int i=0;i<3;i++) { marked[i]=0;tracked[i]=false; }
        gear?.Hide();
    }
    void PlaceSensor()
    {
        Vector3 start=transform.position+Vector3.up*.48f;
        Vector3 end=start+transform.forward*1.45f;
        if(!body.isGrounded || Physics.Linecast(start,end,Geometry) ||
           !Physics.Raycast(end,Vector3.down,out var ground,1.1f,Geometry) || ground.normal.y<.95f ||
           Physics.CheckBox(ground.point+Vector3.up*.135f,new Vector3(.13f,.12f,.13f),Quaternion.identity,Geometry)) {
            feedback="Kein Platz für Sensor";feedbackUntil=elapsed+1;
            return;
        }
        sensor=ground.point;
        placed=elapsed;
        healAt=elapsed+ReconRules.SensorCooldown;
        RangeFX.Sound("ping",sensor,.38f);
    }

    void LaunchProbe()
    {
        launch=eye.transform.position;
        direction=eye.transform.forward;
        // Stop just before the first surface so scan rays start outside it.
        float distance=Physics.Raycast(launch,direction,out var wall,ReconRules.Range,Geometry | (1<<9))
            ?Mathf.Max(0,wall.distance-.09f):ReconRules.Range;
        impact=launch+direction*distance;
        fired=elapsed;
        arrive=fired+distance/ReconRules.Speed;
        flying=true;
        ready=fired+ReconRules.ProbeCooldown;
        RangeFX.Sound("laser",launch,.5f,false);
    }
    Transform Enemy(int i)=>core?team[i+3].transform:squad.Drone(i).transform;

    void UpdateRecon()
    {
        if(health<=0 || ended || (core && !match.Playing)) {
            gear?.Hide();
            return;
        }
        if(gear==null) gear=new PulseGearView();
        if(paused) return;
        float age=elapsed-placed;
        bool deployed=age>=0 && age<ReconRules.Lifetime;
        gear.Sensor(deployed,sensor,age);
        bool scan=flying && elapsed>=arrive;
        if(scan) {
            flying=false;waveAt=elapsed;
            RangeFX.Sound("ping",impact,.7f);
        }
        gear.Probe(flying,launch+direction*((elapsed-fired)*ReconRules.Speed),direction,elapsed-fired);
        gear.Wave(impact,elapsed-waveAt,ReconRules.ProbeRadius);
        bool sample=deployed && elapsed>=nextSample;
        int contacts=0;
        for(int i=0;i<3;i++) {
            var enemy=Enemy(i);
            if(core?!match.Alive(i+3):!enemy.gameObject.activeSelf) { marked[i]=0;tracked[i]=false;continue; }
            var p=enemy.transform.position+Vector3.up*1.36f;
            if(scan && Detect(i,p,impact,true,0,0)) contacts++;
            if(!sample) continue;
            float dt=elapsed-lastSample;
            float speed=tracked[i] && dt>0?Vector3.Distance(lastSeen[i],p)/dt:0;
            Detect(i,p,gear.SensorOrigin,false,age,speed);
            lastSeen[i]=p;tracked[i]=true;
        }
        if(sample) { lastSample=elapsed;nextSample=elapsed+.1f; }
        if(scan) {
            feedback="Scan   /   "+contacts+" erfasst";
            feedbackUntil=elapsed+1.3f;
        }
    }

    bool Detect(int i,Vector3 p,Vector3 origin,bool probe,float age,float speed)
    {
        if(!ReconRules.Detect(probe,age,Vector3.Distance(origin,p),speed,!
           Physics.Linecast(origin,p,Geometry,QueryTriggerInteraction.Ignore))) return false;
        if(!probe && marked[i]<=elapsed) RangeFX.Sound("ping",sensor,.32f);
        marked[i]=ReconRules.Mark(elapsed,marked[i],probe);
        if(core) match.units[i+3].revealUntil=match.Time+marked[i]-elapsed;
        if(core) for(int j=1;j<=2;j++) {
            var ally=match.units[j];
            if(!match.Alive(j) || ally.target>=0) continue;
            ally.last=match.units[i+3].pos;
            ally.memory=Mathf.Max(ally.memory,match.Time+marked[i]-elapsed);
        }
        return true;
    }

    void ReconHud(HudLayout u)
    {
        if(pulse && elapsed<feedbackUntil) u.HealHint(feedback);
        else if(pulse && elapsed-placed<ReconRules.Lifetime)
            u.HealHint("Sensor   /   "+Mathf.CeilToInt(placed+ReconRules.Lifetime-elapsed)+" s");
        for(int i=0;i<3;i++) {
            if(core && !match.Alive(i+3)) continue;
            float left=core?match.units[i+3].revealUntil-match.Time:marked[i]-elapsed;
            if(left<=0) continue;
            var target=Enemy(i).transform.position+Vector3.up*1.36f;
            var p=eye.WorldToViewportPoint(target);
            if(p.z<=0 || p.x<0 || p.x>1 || p.y<0 || p.y>1) continue;
            u.Contact(p.x*u.W,(1-p.y)*u.H,Mathf.RoundToInt(Vector3.Distance(eye.transform.position,target)),
                Mathf.Clamp01(left/.5f));
        }
    }
}
