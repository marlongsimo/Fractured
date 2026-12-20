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
    public bool Ready=>graph.IsValid() && harbor && zones.Length==13 && gun!=null && shield;
    bool dead;

    // Existing preview states stay addressable. New locomotion names that
    // collide with the original clips have a Harbor_ prefix in the controller.
    enum Pose {
        Idle,Walk,Sprint,Crouch,Jump,Land,Aim,Fire,Reload,Hit,Death,Plant,Defuse,
        Harbor_Idle,WalkForward,WalkBackward,StrafeLeft,StrafeRight,Harbor_Sprint,
        CrouchIdle,CrouchWalk,JumpStart,AirLoop,Harbor_Land,Sensor_Place,Dash,SelfHeal
    }
    static readonly int[] hashes=System.Array.ConvertAll(System.Enum.GetNames(typeof(Pose)),
        name=>Animator.StringToHash("Base Layer."+name));
    static readonly int[] grips=System.Array.ConvertAll(new[]{"Grip_Spark","Grip_Rift","Grip_Vesper72"},
        name=>Animator.StringToHash("AdditiveArms."+name));
    static readonly int heal=Animator.StringToHash("UpperBody.Heal_Send");
    static readonly int guard=Animator.StringToHash("UpperBody.Guard_Pulse");
    static readonly int probe=Animator.StringToHash("UpperBody.Probe_Fire");
    bool harbor;
    int equipped=-1;
    float gripWeight,lastShot=-100;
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
        harbor=false;
        hero=next;
        string path=HeroArmor.Path(hero);
        model=Instantiate(Resources.Load<GameObject>(path),transform,false);
        var parts=model.GetComponentsInChildren<Transform>(true);
        foreach(var part in parts) part.gameObject.layer=HitLayer;
        Transform Bone(string name)=>System.Array.Find(parts,b=>b.name==name);
        var socket=Bone("ShieldSocket");
        var forward=socket?model.transform.position-socket.position:Bone("LeftToes").position-Bone("LeftFoot").position;
        forward=Vector3.ProjectOnPlane(forward,Vector3.up);
        model.transform.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(forward,transform.forward,Vector3.up),
            Vector3.up)*model.transform.rotation;

        suit=HeroArmor.Bind(hero,model,Id<3);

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
        if(Id>=3) shield.TeamColor(HeroArmor.Enemy);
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
        harbor=motion.GetLayerCount()>=(hero==HeroId.Vex?2:3);
        if(!harbor)
            Debug.LogWarning("Harbor layers missing. Rebuild Body Motion for "+hero);
    }

    static bool Moving(Pose state)=>state==Pose.Walk || state==Pose.Sprint || state==Pose.WalkForward || state==Pose.WalkBackward ||
        state==Pose.StrafeLeft || state==Pose.StrafeRight || state==Pose.Harbor_Sprint || state==Pose.CrouchWalk;

    Pose Locomotion(float now)
    {
        var velocity=actor.velocity;
        float speed=velocity.Length();
        bool moving=speed>.15f;
        if(now<actor.cover) return moving?Pose.CrouchWalk:Pose.CrouchIdle;
        if(!moving) return hero==HeroId.Vex?Pose.Idle:Pose.Harbor_Idle;

        // CoreBreak's X/Y plane is Unity X/Z. Heading is independent of travel.
        float forward=actor.facing.X*velocity.X+actor.facing.Y*velocity.Y;
        float right=actor.facing.Y*velocity.X-actor.facing.X*velocity.Y;
        bool strafe=pose==Pose.StrafeLeft || pose==Pose.StrafeRight;
        if(Mathf.Abs(right)>Mathf.Abs(forward)*(strafe?.92f:1.08f))
            return right<0?Pose.StrafeLeft:Pose.StrafeRight;
        if(forward<0) return Pose.WalkBackward;
        bool sprint=speed>3 && actor.target<0;
        if(hero==HeroId.Vex) return sprint?Pose.Sprint:Pose.Walk;
        return sprint?Pose.Harbor_Sprint:Pose.WalkForward;
    }

    Pose Choose(CoreBreak match,bool interacting,bool reloading)
    {
        float now=match.Time;
        if(dead) return Pose.Death;
        if(interacting) return match.State==CoreBreak.Phase.Armed?Pose.Defuse:Pose.Plant;
        if(harbor && hero==HeroId.Pulse && actor.skill=="Sensor" &&
           now-actor.skillAt<CoreBreak.SensorPlacement) return Pose.Sensor_Place;
        if(harbor && hero==HeroId.Vex && actor.skill=="Heal" &&
            now-actor.skillAt<CoreBreak.VexHealDuration) return Pose.SelfHeal;
        if(reloading) return Pose.Reload;
        if(now<actor.dashUntil) return harbor?Pose.Dash:Pose.Sprint;
        if(now-actor.hitAt<.28f && actor.hitAt>=actor.firedAt) return Pose.Hit;
        if(harbor) {
            var travel=Locomotion(now);
            // The stationary legacy Fire take includes the aiming pose. In motion
            // keep the feet cycling and let the equipped weapon supply the shot.
            if((travel==Pose.Idle || travel==Pose.Harbor_Idle) && now-actor.firedAt<.3f) return Pose.Fire;
            return travel;
        }
        if(now-actor.firedAt<.30f) return Pose.Fire;
        if(actor.speed>.15f) return actor.speed>4.5f?Pose.Sprint:Pose.Walk;
        if(now<actor.cover) return Pose.Crouch;
        return actor.target>=0?Pose.Aim:Pose.Idle;
    }

    void HarborArms(Pose state,float now,float dt,bool reset)
    {
        if(reset || equipped!=actor.gun) {
            equipped=actor.gun;
            motion.Play(grips[equipped],1,0);
        }
        bool carrying=state==Pose.Idle || state==Pose.Harbor_Idle || state==Pose.CrouchIdle || Moving(state);
        bool aiming=carrying && state!=Pose.Sprint && state!=Pose.Harbor_Sprint &&
            (actor.target>=0 || now-actor.firedAt<.5f);
        float weight=aiming?1:0;
        gripWeight=reset || state==Pose.SelfHeal || state==Pose.Dash?weight:Mathf.MoveTowards(gripWeight,weight,dt/.12f);
        motion.SetLayerWeight(1,gripWeight);
        if(hero==HeroId.Vex) return;

        // These are one-handed gestures. Their mask leaves the right-hand grip
        // intact. Match age keeps the contact frames independent of gait speed.
        float age=now-actor.skillAt;
        int gesture=0;
        float length=0;
        if(hero==HeroId.Lyra && actor.skill=="Heal") { gesture=heal; length=.8f; }
        if(hero==HeroId.Lyra && actor.skill=="Guard") { gesture=guard; length=.6f; }
        if(hero==HeroId.Pulse && actor.skill=="Probe") { gesture=probe; length=.55f; }
        float blend=0;
        if(gesture!=0 && age>=0 && age<length && (carrying || state==Pose.Fire || state==Pose.Hit)) {
            motion.Play(gesture,2,Mathf.Clamp01((age-dt)/length));
            blend=Mathf.SmoothStep(0,1,Mathf.Min(age,length-age)/.08f);
        }
        motion.SetLayerWeight(2,blend);
    }

    void Animate(Pose state,float dt,float now,float duration,bool reset)
    {
        float stamp=state==Pose.Fire?actor.firedAt:state==Pose.Hit?actor.hitAt:
            (state==Pose.Sensor_Place || state==Pose.Dash || state==Pose.SelfHeal)?actor.skillAt:0;
        if(reset) motion.Play(hashes[(int)state],0,0);
        else if(state!=pose || poseStart!=stamp) {
            bool gait=Moving(pose) && Moving(state);
            float fade=state==Pose.Dash?.025f:gait?.16f:state==Pose.Fire?.035f:state==Pose.Hit?.055f:.1f;
            float offset=0;
            if(gait) {
                var old=motion.IsInTransition(0)?motion.GetNextAnimatorStateInfo(0):motion.GetCurrentAnimatorStateInfo(0);
                // All Harbor movement cycles put foot contacts at 0 and 50%.
                float seconds=state==Pose.CrouchWalk?1.4f:state==Pose.Harbor_Sprint?.7f:
                    state==Pose.Walk?32f/30:state==Pose.Sprint?22f/30:1;
                offset=Mathf.Repeat(old.normalizedTime,1)*seconds;
            }
            motion.CrossFadeInFixedTime(hashes[(int)state],fade,0,offset);
        }
        if(harbor) HarborArms(state,now,dt,reset);
        pose=state;
        poseStart=stamp;
        motion.SetSpeed(state==Pose.Reload?1.8f/duration:1);
        graph.Evaluate(dt);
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
        if(reset) { pose=Pose.Idle; lastShot=-100; }
        if(graph.IsValid()) Animate(state,Mathf.Max(0,dt),now,duration,reset);
        gun.Sync(actor.gun,reload,!dead && !interacting,dt);
        if(actor.firedAt>=0 && actor.firedAt!=lastShot) {
            lastShot=actor.firedAt;
            if(!dead && !interacting) gun.Shot();
        }
        int points=dead?0:actor.shield+actor.GuardAt(now);
        if(shield.gameObject.activeSelf!=(points>0)) shield.gameObject.SetActive(points>0);
        shield.SetPoints(points);
        bool reveal=Id>=3 && now<actor.revealUntil;
        bool hit=!dead && now-actor.hitAt<.12f;
        HeroArmor.Tint(suit,dead,hit,reveal);
    }
}
