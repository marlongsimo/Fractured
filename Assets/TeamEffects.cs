using UnityEngine;

public partial class Range2080
{
    // One instance per side, reused when the player switches heroes.
    readonly LyraDroneView[] medics=new LyraDroneView[2];
    readonly PulseGearView[] scanners=new PulseGearView[2];
    readonly float[] lastSkill=new float[6];
    readonly Vector3[] scanCenter=new Vector3[2];

    void TeamEffects()
    {
        for(int side=0;side<2;side++) {
            bool medic=false,scanner=false;
            for(int i=side==0?1:3;i<side*3+3;i++) {
                var a=match.units[i];
                if(!match.Playing || !match.Alive(i)) {
                    lastSkill[i]=-100;
                    continue;
                }
                // Match VEX's heal sound to chest contact at the dose frame.
                if(a.hero==HeroId.Vex && a.skill=="Heal" &&
                    match.Time<a.skillAt+CoreBreak.VexHealImpact) continue;
                bool cast=a.skillAt>lastSkill[i];
                lastSkill[i]=a.skillAt;
                if(cast) {
                    string clip=a.skill=="Guard"?"shield_equip":a.skill=="Dash"?"dash":"ping";
                    RangeFX.Sound(clip,Aim(i),.48f);
                }
                if(a.hero==HeroId.Lyra) {
                    medic=true;
                    var view=medics[side]??(medics[side]=new LyraDroneView(arena.transform,9));
                    var root=team[i].transform;
                    var pos=Aim(i)-root.right*.49f+Vector3.up*(.31f+.03f*Mathf.Sin(3*match.Time));
                    if(Physics.Linecast(Aim(i),pos,Geometry)) { view.Show(false);continue; }
                    Vector3? end=null;
                    if(a.skill=="Heal" && match.Time-a.skillAt>=14f/30 && match.Time-a.skillAt<1 && match.Alive(a.skillTarget)) {
                        var target=Aim(a.skillTarget);
                        if(!Physics.Linecast(pos,target,Geometry)) end=target;
                    }
                    view.Show(true);
                    view.Pose(pos,end.HasValue && (end.Value-pos).sqrMagnitude>.001f?
                        Quaternion.LookRotation(end.Value-pos):root.rotation,match.Time,match.User==i,end);
                } else if(a.hero==HeroId.Pulse) {
                    scanner=true;
                    var view=scanners[side]??(scanners[side]=new PulseGearView(arena.transform));
                    float age=match.Time-a.sensorAt;
                    // Ground contact at frame 20. Unfold by the sensor activation time.
                    float contact=20f/30;
                    float open=age<ReconRules.Deploy?Mathf.InverseLerp(contact,ReconRules.Deploy,age)*ReconRules.Deploy:age;
                    view.Sensor(age>=contact && age<ReconRules.Lifetime,World(a.sensor),open);
                    if(cast && a.skill=="Probe") scanCenter[side]=World(match.units[a.skillTarget].pos);
                    view.Wave(scanCenter[side],match.Time-a.skillAt-.3f,a.skill=="Probe"?ReconRules.ProbeRadius:0);
                }
            }
            if(!medic) medics[side]?.Show(false);
            if(!scanner) scanners[side]?.Hide();
        }
    }
}
