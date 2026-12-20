using UnityEngine;

public partial class Range2080 : MonoBehaviour
{
    CharacterController body;
    Camera eye;
    VesperView weapon;
    WeaponProfile profile;
    RelaySquad squad;
    readonly HitSlow slow=new HitSlow();
    WeaponState gun;
    int practiceGun=2;
    bool critical;
    float reload=>gun.ReloadEnd;
    float pitch, vertical, ready, hit, dashEnd, healAt, hurt, elapsed;
    float focus, blend, stride, speed, burst, cone, gait, foot, noise, standing;
    int health, damage;
    bool showAI;
    bool ended, explore, crouch, sprint, ads;
    Vector3 dash;
    Vector2 sway,recoil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Fracture").AddComponent<Range2080>();

    void Start()
    {
        eye = Camera.main;
        if (!eye) eye = new GameObject("View").AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color(.42f,.76f,.96f);
        eye.nearClipPlane = .03f;
        eye.transform.SetParent(transform,false);
        eye.transform.localPosition = Vector3.up * 1.55f;
        if (!FindFirstObjectByType<Light>()) {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48,35,0);
        }
        NeoHarbor.Build();
        if(!FindFirstObjectByType<AudioListener>()) eye.gameObject.AddComponent<AudioListener>();
        SetupCore();
        profile=profiles[2];
        squad=new RelaySquad { Incoming=Incoming };
        weapon=gameObject.AddComponent<VesperView>();
        weapon.Setup(eye);
        gameObject.layer=8;
        body = gameObject.AddComponent<CharacterController>();
        body.center = Vector3.up;
        body.radius = .35f;
        body.height=2;
        options.Load();
        NewMatch();
        EnterFront();
        if(!Application.isEditor && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fracturedSmoke")>=0)
            StartCoroutine(SmokeTest());
    }

    void ResetRound()
    {
        RangeFX.StopAudio();
        RangeFX.Advance(float.MaxValue);
        paused=false;
        if(hud!=null) hud.click=0;
        weapon.ResetPose();
        body.enabled=false;
        body.height=2;
        body.center=Vector3.up;
        transform.SetPositionAndRotation(new Vector3(0,.04f,-9),Quaternion.identity);
        body.enabled=true;
        eye.transform.localRotation=Quaternion.identity;
        eye.transform.localPosition=Vector3.up*1.55f;
        pitch=vertical=elapsed=ready=hit=dashEnd=healAt=hurt=0;
        focus=blend=stride=speed=burst=gait=foot=noise=standing=0;
        cone=profile.hip;
        recoil=sway=Vector2.zero;
        ended=crouch=sprint=ads=false;
        health=200;
        slow.Clear();
        squad.Reset(!core && !explore);
        ResetDrone();
        ResetRecon();
        practiceGuard=0;
        RoundSpawn();
        Pointer(Buying);
    }

    void Step(string clip,float volume)
    {
        noise=volume;
        float radius=clip=="step"?(crouch?2f:sprint?16f:6f):clip=="dash"?17f:19f;
        Hear(elapsed,radius);
        if(clip=="step") RangeFX.Footstep(transform.position,volume);
        else RangeFX.Sound(clip,transform.position,volume);
    }

    float Penalty(float t)=>core?match.units[0].slow.Reduction(match.Time):slow.Reduction(t);

    void Move(float t,float dt)
    {
        noise=Mathf.MoveTowards(noise,0,dt*1.8f);
        bool working=core && (match.User==0 || (Input.GetKey(KeyCode.G) && match.Eligible(0)));
        crouch=working || Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.C);
        if(!crouch && body.height<2)
            crouch=Physics.CheckCapsule(transform.position+Vector3.up*.92f,
                transform.position+Vector3.up*1.65f,.345f,~(1<<8),QueryTriggerInteraction.Ignore);
        float height=crouch?1.18f:2;
        if(!Mathf.Approximately(body.height,height)) {
            body.height=height;
            body.center=Vector3.up*height*.5f;
        }
        standing=Mathf.MoveTowards(standing,crouch?1:0,dt/.2f);
        eye.transform.localPosition=Vector3.up*Mathf.Lerp(1.55f,.94f,Mathf.SmoothStep(0,1,standing));
        ads=!working && Input.GetMouseButton(1);
        blend=Mathf.MoveTowards(blend,ads && reload==0?1:0,dt/profile.aimSeconds);
        focus=Mathf.SmoothStep(0,1,blend);
        var mouse=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        sway=Vector2.Lerp(sway,Vector2.ClampMagnitude(mouse,5),1-Mathf.Exp(-16*dt));
        float sens=(working?.4f:2-.6f*focus)*options.Sensitivity;
        transform.Rotate(0,mouse.x*sens,0);
        pitch=Mathf.Clamp(pitch-mouse.y*sens,-85,85);
        recoil=Vector2.MoveTowards(recoil,Vector2.zero,profile.recovery*dt);
        eye.transform.localRotation=Quaternion.Euler(pitch-recoil.y,recoil.x,0);
        var dir=(transform.forward*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal")).normalized;
        sprint=!crouch && !ads && Input.GetKey(KeyCode.LeftShift);
        float rate=(ads||crouch?1.8f:sprint?7:4)*profile.moveScale*(1-Penalty(t));
        if(!working && (!core || elapsed>=equipAt) && Input.GetKeyDown(KeyCode.E) && t>=ready) {
            if(lyra) Protect();
            else if(pulse) LaunchProbe();
            else {
                dash=dir.sqrMagnitude>0?dir:transform.forward;
                dashEnd=t+CoreBreak.VexDashDuration;
                ready=t+5;
                Step("dash",.9f);
            }
        }
        if(pulse && !working && (!core || elapsed>=equipAt) && Input.GetKeyDown(KeyCode.Q) && t>=healAt)
            PlaceSensor();
        bool floor=body.isGrounded;
        if(floor) {
            vertical=-2;
            if(Input.GetKeyDown(KeyCode.Space)) {
                vertical=7;
                Step("jump",1);
            }
        }
        vertical-=22*dt;
        float dashTime=Mathf.Clamp(dashEnd-t,0,dt);
        var flags=body.Move(dash*(24*dashTime)+dir*(rate*(dt-dashTime))+Vector3.up*(vertical*dt));
        if((flags&CollisionFlags.Above)!=0) vertical=0;
        speed=Vector3.ProjectOnPlane(body.velocity,Vector3.up).magnitude;
        if(!floor && body.isGrounded && vertical< -4) Step("land",1);
        gait=Mathf.MoveTowards(gait,body.isGrounded?Mathf.Clamp01(speed/7):0,dt*8);
        if(body.isGrounded && speed>.1f && t>=dashEnd) {
            stride+=dt*speed*1.95f;
            foot+=dt*speed;
            if(foot>=(crouch?1.03f:sprint?2:1.55f)) {
                foot=0;
                Step("step",crouch?.12f:sprint?.88f:.38f);
            }
        }
    }

    void Update()
    {
        if(!Input.GetMouseButton(0)) waitForRelease=false;
        if(HandleMenu()) return;
        if(Input.GetKeyDown(KeyCode.F3)) showAI=!showAI;
        if(Input.GetKeyDown(KeyCode.V)) {
            weapon.vex.Toggle();
            weapon.vex.Shield(core?match.ShieldTier:0,match.State==CoreBreak.Phase.Buy?25*match.ShieldTier:match.units[0].shield);
            return;
        }
        if(weapon.vex.Showing) {
            if(Input.GetKeyDown(KeyCode.Escape)) weapon.vex.Toggle();
            else weapon.vex.RotateHero();
            return;
        }
        if(Input.GetKeyDown(KeyCode.F)) {
            if(core) { core=false;explore=false;ResetRound(); }
            else if(!explore) { explore=true;ResetRound(); }
            else { core=true;explore=false;NewMatch(); }
            return;
        }
        if(!core && Input.GetKeyDown(KeyCode.H)) {
            ChooseHero(NextHero);
            return;
        }
        if(core && Input.GetKeyDown(KeyCode.T) && match.State==CoreBreak.Phase.Complete) {
            NewMatch();return;
        }
        if(!core) {
            for(int i=0;i<profiles.Length;i++) {
                if(!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) continue;
                practiceGun=i;
                ResetRound();
                return;
            }
            if(Input.GetKeyDown(KeyCode.T)) ResetRound();
        }
        if(!Buying && Cursor.lockState!=CursorLockMode.Locked) {
            paused=true;
            Pointer(true);
            return;
        }
        float dt=Time.deltaTime, t=elapsed+=dt;
        RangeFX.Advance(dt);
        if(core) { UpdateCore(dt);return; }
        if(!pulse) Heal();
        Move(t,dt);
        Physics.SyncTransforms();
        if(!explore) {
            if(t>=practiceGuardEnd) practiceGuard=0;
            int loss=squad.Tick(t,body,slow,ref practiceGuard);
            if(loss>0) { health=Mathf.Max(0,health-loss); hurt=t+.3f; }
            if(health==0 || t>=60) { ended=true; return; }
        }
        Physics.SyncTransforms();
        Shoot(t,dt);
    }

    void Shoot(float t,float dt)
    {
        if(t>gun.Next+.05f) burst=Mathf.MoveTowards(burst,0,dt*10);
        cone=profile.Cone(focus,speed,body.isGrounded,burst);
        gun.Advance(t);
        if(Input.GetKeyDown(KeyCode.B)) gun.Switch();
        bool manual=Input.GetKeyDown(KeyCode.R);
        if((manual || (gun.Ammo==0 && t>=gun.Next)) && gun.Reload(t)) {
            Hear(t,5);
            RangeFX.Sound("reload",transform.position,.72f,false,profile.reloadSeconds);
            return;
        }
        if(waitForRelease || !gun.Fire(t,Input.GetMouseButtonDown(0),Input.GetMouseButton(0))) return;
        weapon.Fire(t);
        Hear(t,30);
        RangeFX.Shot(core?match.Gun:practiceGun,transform.position,false);
        var offset=Random.insideUnitCircle*Mathf.Tan(cone*Mathf.Deg2Rad);
        Vector3 direction=eye.transform.TransformDirection(new Vector3(offset.x,offset.y,1).normalized);
        float gain=Mathf.Lerp(1,.68f,focus)*(1+.065f*burst);
        var kick=new Vector2(profile.Horizontal(gun.PatternIndex),profile.rise);
        recoil=Vector2.ClampMagnitude(recoil+kick*gain,7);
        burst=Mathf.Min(8,burst+1);
        var ray=new Ray(eye.transform.position,direction);
        if(!Physics.Raycast(ray,out RaycastHit result,profile.range,~(1<<8))) return;
        float factor=gun.Power;
        var first=result.collider;
        var cover=first.GetComponent<LightCover>();
        if(cover && cover.Factor(profile)>0) {
            RangeFX.Impact(result,false);
            factor*=cover.Factor(profile);
            // Keep the original ray origin so penetration never resets the distance curve.
            var hits=Physics.RaycastAll(ray,profile.range,~(1<<8));
            float nearest=float.PositiveInfinity;
            foreach(var candidate in hits) {
                if(candidate.collider==first || candidate.distance>=nearest) continue;
                nearest=candidate.distance;
                result=candidate;
            }
            if(float.IsInfinity(nearest)) return;
        }
        var pawn=core?result.collider.GetComponentInParent<HeroPawn>():null;
        var target=core?null:result.collider.GetComponentInParent<RelayDrone>();
        RangeFX.Impact(result,target || (pawn && pawn.Id>=3));
        if(!target && !pawn) return;
        var zone=Zone(result);
        int amount=profile.DamageAt(result.distance,zone,factor);
        if(amount<=0) return;
        if(core) {
            int id=pawn.Id;
            if(id<3 || !match.Alive(id)) return;
            var victim=match.units[id];
            bool shielded=victim.shield+LyraGuard.Points(match,id)>0;
            match.Hit(0,id,amount,profile.Class,profile.slowStrength,profile.slowSeconds);
            if(shielded && victim.shield+victim.GuardAt(match.Time)==0) crackUntil=t+.5f;
        } else squad.Hit(target,amount,t,profile,transform.position);
        damage=amount;
        critical=zone==HitZone.Head;
        if(critical) headUntil=t+.36f;
        hit=t+.19f;
        RangeFX.Sound(critical?"crit":"ping",transform.position,.4f,false);
        ended=!core && squad.Score>=5;
    }

    static HitZone Zone(RaycastHit hit)
    {
        switch(hit.collider.name) {
            case "SensorHead":case "Head":return HitZone.Head;
            case "Hover_L":case "Hover_R":case "Arm":return HitZone.Arm;
            case "Leg":return HitZone.Leg;
            case "Abdomen":return HitZone.Abdomen;
            default:return HitZone.Body;
        }
    }

    void LateUpdate()
    {
        if(front || settings || paused || ended || weapon.vex.Showing) return;
        FlyDrone();
        if(pulse) UpdateRecon();
        if(core && !match.Alive(0)) return;
        bool usingCore=core && match.User==0;
        bool defuse=usingCore && match.State==CoreBreak.Phase.Armed;
        float progress=usingCore?match.Progress/(defuse?CoreBreak.Defuse:CoreBreak.Plant):0;
        weapon.Animate(elapsed,reload,focus,stride,gait,sway,profile.reloadSeconds,
            usingCore?device:null,progress,defuse,core?equipAt-elapsed:0);
    }
}
