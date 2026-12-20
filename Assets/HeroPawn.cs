using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// World-space presentation of a simulated Core Break actor. The match owns
// movement, health and shot timing. Only the bone hitboxes participate in physics.
public sealed class HeroPawn : MonoBehaviour
{
    const int HitLayer=9;
    public int Id { get; private set; }
    public Vector3 Muzzle=>gun!=null?gun.Muzzle:transform.position+Vector3.up*1.35f;
    CoreBreak.Actor actor;
    HeroId hero;
    GameObject model;
    Material suit;
    HeroGun gun;
    ShieldCells shield;
    Collider[] zones;
    public bool Ready=>graph.IsValid() && zones.Length==13 && gun!=null && shield;
    bool dead;

    // Indices follow BodyMotion.Names and the generated per-hero controller.
    enum Pose { Idle,Walk,Sprint,Crouch,Jump,Land,Aim,Fire,Reload,Hit,Death,Plant,Defuse }
    static readonly int[] hashes=System.Array.ConvertAll(BodyMotion.Names,
        name=>Animator.StringToHash("Base Layer."+name));
    PlayableGraph graph;
    AnimatorControllerPlayable motion;
    Pose pose;
    float poseStart;

    public void Setup(int id)
    {
        Id=id;
        gameObject.layer=HitLayer;
    }


    void Release()
    {
        if(graph.IsValid()) graph.Destroy();
        if(model) {
            model.SetActive(false);
            Destroy(model);
        }
        if(suit) Destroy(suit);
    }
    void OnDestroy()=>Release();

    void Build(HeroId next)
    {
        Release();
        hero=next;
        string path=hero==HeroId.Vex?"Vex/Vex":$"{hero}Rig/Models/{hero}";
        model=Instantiate(Resources.Load<GameObject>(path),transform,false);
        var parts=model.GetComponentsInChildren<Transform>(true);
        foreach(var part in parts) part.gameObject.layer=HitLayer;
        Transform Bone(string name)=>System.Array.Find(parts,b=>b.name==name);
        var socket=Bone("ShieldSocket");
        var forward=socket?model.transform.position-socket.position:Bone("LeftToes").position-Bone("LeftFoot").position;
        forward=Vector3.ProjectOnPlane(forward,Vector3.up);
        model.transform.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(forward,transform.forward,Vector3.up),
            Vector3.up)*model.transform.rotation;

        suit=AtlasMaterial.Create(hero==HeroId.Vex?path:$"{hero}Rig/Textures/{hero}",2);
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)) {
            r.sharedMaterial=suit;
            if(r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
        }

        // Construct in metres from the rest pose, then preserve world scale when
        // parenting to a bone. Imported armatures can have a local scale of 100.
        float scale=(Bone("Head").position.y-transform.position.y)/1.606f;
        Vector3 up=transform.up*scale;
        void Segment(string name,Transform bone,Vector3 start,Vector3 end,float radius)
        {
            var obj=new GameObject(name){layer=HitLayer};
            obj.transform.SetPositionAndRotation((start+end)*.5f,Quaternion.FromToRotation(Vector3.up,end-start));
            obj.transform.SetParent(bone,true);
            var shape=obj.AddComponent<CapsuleCollider>();
            shape.radius=radius*scale;
            shape.height=Vector3.Distance(start,end)+shape.radius*2;
        }
        var head=Bone("Head");
        var center=head.position+transform.forward*(.014f*scale);
        Segment("Head",head,center+.012f*up,center+.095f*up,.116f);
        var upper=Bone("UpperChest");
        var chest=Bone("Chest");
        var hips=Bone("Hips");
        Segment("Body",upper,upper.position-.045f*up,upper.position+.032f*up,.173f);
        Segment("Abdomen",Bone("Spine"),hips.position+.017f*up,chest.position-.096f*up,.145f);
        foreach(string side in new[]{"Left","Right"}) {
            var arm=Bone(side+"UpperArm");
            var elbow=Bone(side+"LowerArm");
            var hand=Bone(side+"Hand");
            var thigh=Bone(side+"UpperLeg");
            var knee=Bone(side+"LowerLeg");
            var ankle=Bone(side+"Foot");
            Segment("Arm",arm,arm.position,elbow.position,.075f);
            Segment("Arm",elbow,elbow.position,hand.position,.06f);
            Segment("Leg",thigh,thigh.position,knee.position,.093f);
            Segment("Leg",knee,knee.position,ankle.position,.075f);
            Segment("Leg",ankle,ankle.position,Bone(side+"Toes").position,.057f);
        }
        zones=model.GetComponentsInChildren<Collider>(true);
        var back=socket?socket.position:upper.position+up*.033f-transform.forward*.185f;
        shield=ShieldMount.Attach(socket?socket:upper,back,-transform.forward,HitLayer);
        gun=new HeroGun(Bone("RightHand"),Bone("LeftHand"));

        var animator=model.GetComponent<Animator>();
        var controller=Resources.Load<RuntimeAnimatorController>($"BodyMotion/{hero}_Body");
        if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.isHuman || !controller) {
            Debug.LogWarning($"Missing {hero} Humanoid or controller. Use Tools > Fractured > Build Body Motion.");
            return;
        }
        animator.enabled=true;
        animator.applyRootMotion=false;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        // A manual graph samples the pose before weapon alignment and respects pause.
        graph=PlayableGraph.Create("Core Break "+Id);
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        motion=AnimatorControllerPlayable.Create(graph,controller);
        AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(motion);
        graph.Play();
    }

    Pose Choose(CoreBreak match,bool interacting,bool reloading)
    {
        float now=match.Time;
        if(dead) return Pose.Death;
        if(interacting) return match.State==CoreBreak.Phase.Armed?Pose.Defuse:Pose.Plant;
        if(reloading) return Pose.Reload;
        if(now<actor.dashUntil) return Pose.Sprint;
        if(now-actor.hitAt<.28f && actor.hitAt>=actor.firedAt) return Pose.Hit;
        if(now-actor.firedAt<.30f) return Pose.Fire;
        if(actor.speed>.15f) return actor.speed>4.5f?Pose.Sprint:Pose.Walk;
        if(now<actor.cover) return Pose.Crouch;
        return actor.target>=0?Pose.Aim:Pose.Idle;
    }

    public void Sync(CoreBreak match,float dt)
    {
        var next=match.units[Id];
        bool reset=actor!=next || !model || hero!=next.hero;
        actor=next;
        transform.position=new Vector3(actor.pos.X,0,actor.pos.Y);
        var facing=new Vector3(actor.facing.X,0,actor.facing.Y);
        if(facing.sqrMagnitude>.0001f) transform.rotation=Quaternion.LookRotation(facing);
        if(!model || hero!=actor.hero) Build(actor.hero);
        bool fallen=actor.hp<=0;
        if(reset || fallen!=dead) {
            dead=fallen;
            foreach(var zone in zones) zone.enabled=!dead;
        }
        float now=match.Time;
        bool interacting=!dead && match.User==Id;
        float reload=-1, duration=actor.weapon?.Profile.reloadSeconds??1.8f;
        if(!dead && actor.reloadEnd>now) reload=Mathf.Clamp01(1-(actor.reloadEnd-now)/duration);
        var state=Choose(match,interacting,reload>=0);
        if(graph.IsValid()) {
            float stamp=state==Pose.Fire?actor.firedAt:state==Pose.Hit?actor.hitAt:0;
            if(reset) motion.Play(hashes[(int)state],0,0);
            else if(state!=pose || poseStart!=stamp) {
                float fade=state==Pose.Fire?.035f:state==Pose.Hit?.055f:.1f;
                motion.CrossFadeInFixedTime(hashes[(int)state],fade,0,0f);
            }
            pose=state;
            poseStart=stamp;
            motion.SetSpeed(state==Pose.Reload?1.8f/duration:1);
            graph.Evaluate(Mathf.Max(0,dt));
        }
        gun.Sync(actor.gun,reload,!dead && !interacting);
        int points=dead?0:actor.shield+actor.GuardAt(now);
        if(shield.gameObject.activeSelf!=(points>0)) shield.gameObject.SetActive(points>0);
        shield.SetPoints(points);
        bool reveal=Id>=3 && now<actor.revealUntil;
        bool hit=!dead && now-actor.hitAt<.12f;
        var team=Id<3?new Color(.25f,.96f,1):new Color(1,.26f,.19f);
        var tint=reveal?new Color(1,.77f,.08f):team;
        suit.color=dead?Color.gray:hit?Color.white*1.75f:Color.Lerp(Color.white,tint,.58f);
        suit.SetColor("_EmissionColor",dead?Color.black:hit?Color.white*6:tint*(reveal?6:3));
    }
}
