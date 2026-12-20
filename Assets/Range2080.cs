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
        Application.targetFrameRate = 60;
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
        squad=new RelaySquad();
        weapon=gameObject.AddComponent<VesperView>();
        weapon.Setup(eye);
        gameObject.layer=8;
        body = gameObject.AddComponent<CharacterController>();
        body.center = Vector3.up;
        body.radius = .35f;
        body.height=2;
        NewMatch();
    }

    void ResetRound()
    {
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
        RoundSpawn();
    }

    void Step(string clip,float volume)
    {
        noise=volume;
        float radius=clip=="step"?(crouch?2f:sprint?16f:6f):clip=="dash"?17f:19f;
        Hear(elapsed,radius);
        RangeFX.Sound(clip,transform.position,volume);
    }

    float Penalty(float t)=>core?match.units[0].slow.Reduction(match.Time):slow.Reduction(t);

    void Move(float t,float dt)
    {
        noise=Mathf.MoveTowards(noise,0,dt*1.8f);
        crouch=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.C);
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
        ads=Input.GetMouseButton(1);
        blend=Mathf.MoveTowards(blend,ads && reload==0?1:0,dt/profile.aimSeconds);
        focus=Mathf.SmoothStep(0,1,blend);
        var mouse=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
        sway=Vector2.Lerp(sway,Vector2.ClampMagnitude(mouse,5),1-Mathf.Exp(-16*dt));
        float sens=2-.6f*focus;
        transform.Rotate(0,mouse.x*sens,0);
        pitch=Mathf.Clamp(pitch-mouse.y*sens,-85,85);
        recoil=Vector2.MoveTowards(recoil,Vector2.zero,profile.recovery*dt);
        eye.transform.localRotation=Quaternion.Euler(pitch-recoil.y,recoil.x,0);
        var dir=(transform.forward*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal")).normalized;
        sprint=!crouch && !ads && Input.GetKey(KeyCode.LeftShift);
        float rate=(ads||crouch?1.8f:sprint?7:4)*profile.moveScale*(1-Penalty(t));
        if(Input.GetKeyDown(KeyCode.E) && t>=ready) {
            dash=dir.sqrMagnitude>0?dir:transform.forward;
            dashEnd=t+.16f;
            ready=t+5;
            Step("dash",.9f);
        }
        bool floor=body.isGrounded;
        if(floor) {
            vertical=-2;
            if(Input.GetKeyDown(KeyCode.Space)) {
                vertical=7;
                Step("jump",1);
            }
        }
        vertical-=22*dt;
        var flags=body.Move(((t<dashEnd?dash*24:dir*rate)+Vector3.up*vertical)*dt);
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
        if(ended) return;
        if(Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState=CursorLockMode.None; return; }
        if(Cursor.lockState!=CursorLockMode.Locked) {
            if(Input.GetMouseButtonDown(0)) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        float dt=Time.deltaTime, t=elapsed+=dt;
        if(core) { UpdateCore(dt);return; }
        if(Input.GetKeyDown(KeyCode.Q) && t>=healAt && health<200) {
            health=Mathf.Min(200,health+65);
            healAt=t+10;
        }
        Move(t,dt);
        Physics.SyncTransforms();
        if(!explore) {
            int loss=squad.Tick(t,body,slow);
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
        if(!gun.Fire(t,Input.GetMouseButtonDown(0),Input.GetMouseButton(0))) return;
        weapon.Fire(t);
        Hear(t,30);
        RangeFX.Sound("shot",transform.position,.85f,false);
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
        var target=result.collider.GetComponentInParent<RelayDrone>();
        RangeFX.Impact(result,target!=null);
        if(!target) return;
        var zone=Zone(result);
        int amount=profile.DamageAt(result.distance,zone,factor);
        if(amount<=0) return;
        if(core) {
            int id=System.Array.IndexOf(team,target);
            if(id<3 || !match.Alive(id)) return;
            match.Hit(0,id,amount,profile.Class,profile.slowStrength,profile.slowSeconds);
            target.Flash(t+.12f);
        } else squad.Hit(target,amount,t,profile,transform.position);
        damage=amount;
        critical=zone==HitZone.Head;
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
        if(!weapon.vex.Showing && (!core || match.Alive(0))) weapon.Animate(elapsed,reload,focus,stride,gait,sway,profile.reloadSeconds);
    }

    static void Bar(float x,float y,float width,float height,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void OnGUI()
    {
        float w=Screen.width,h=Screen.height;
        float scale=Mathf.Min(w/1200,h/675);
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        Color mint=new Color(.27f,.98f,.89f);
        Color dark=new Color(.018f,.06f,.11f,.88f);
        Color coral=new Color(1,.36f,.18f);
        void Text(float x,float y,string label,int size,Color color) {
            style.fontSize=Mathf.Max(10,Mathf.RoundToInt(size*scale));
            style.normal.textColor=color;
            GUI.Label(new Rect(x-310*scale,y-24*scale,620*scale,48*scale),label,style);
        }
        if(weapon.vex.Showing) {
            Text(w/2,36*scale,"VEX    /    DUELLANT",24,mint);
            Text(w/2,h-36*scale,"A / D   Drehen      V   Zurück",18,Color.white);
            return;
        }
        string Cd(float until)=>until<=elapsed?"bereit":Mathf.CeilToInt(until-elapsed)+" s";
        string stance=!body.isGrounded?"LUFT":crouch?"GEDUCKT":ads?"VISIER":speed<.1f?"STAND":sprint?"SPRINT":"GEHEN";
        Bar(24*scale,22*scale,256*scale,40*scale,dark);
        Text(152*scale,42*scale,"NEO HARBOR    /    0.9.4",17,mint);
        if(core && CoreHud(w,h,scale,mint,dark,coral,Text)) return;
        if(!core) Bar(w/2-153*scale,22*scale,306*scale,40*scale,dark);
        if(!core) Text(w/2,42*scale,explore?"ERKUNDUNG     F  Core Break":$"RELAY   {squad.Score} / 5      {Mathf.Max(0,Mathf.CeilToInt(60-elapsed))} s",18,Color.white);
        Bar(24*scale,h-82*scale,268*scale,60*scale,elapsed<hurt?Color.red:dark);
        Text(91*scale,h-58*scale,$"VEX   {health}",19,Color.white);
        Text(206*scale,h-58*scale,stance,14,mint);
        for(int i=0;i<5;i++) Bar((249+i*7)*scale,h-(50+3*i)*scale,4*scale,(5+i*3)*scale,noise>i*.2f?coral:Color.gray);
        Bar(38*scale,h-38*scale,236*scale*health/200,6*scale,mint);
        Bar(w-288*scale,h-82*scale,264*scale,60*scale,dark);
        Text(w-203*scale,h-52*scale,reload>0?"LADEN":CoreBreak.Names[core?match.Gun:practiceGun],17,mint);
        Text(w-83*scale,h-52*scale,$"{gun.Ammo:00} / {gun.Reserve:00}",21,Color.white);
        Bar(w-288*scale,h-118*scale,264*scale,32*scale,dark);
        string mode=gun.Ammo+gun.Reserve==0?"MAGAZIN UND RESERVE LEER":
            gun.Label+(profile.modes.Length>1?"   [B]":"")+"    "+profile.rpm+" RPM";
        Text(w-156*scale,h-102*scale,mode,14,gun.Ammo==0?coral:mint);
        if(reload>0) Bar(w-280*scale,h-32*scale,248*scale*Mathf.Clamp01(1-(reload-elapsed)/profile.reloadSeconds),4*scale,mint);
        Bar(w/2-162*scale,h-68*scale,324*scale,38*scale,dark);
        Text(w/2,h-49*scale,$"E   Dash {Cd(ready)}     Q   Heilung {Cd(healAt)}",15,Color.white);
        float x=w/2,y=h/2;
        if(ended || Cursor.lockState!=CursorLockMode.Locked) {
            Bar(x-240*scale,y-61*scale,480*scale,122*scale,dark);
            Text(x,y-20*scale,ended?(squad.Score>=5?"SEKTOR GESICHERT":"MISSION GESCHEITERT"):"KLICK ZUM START",25,mint);
            Text(x,y+21*scale,ended?"T   Neustart     F   Modus wechseln":"F   Modus wechseln     V   VEX ansehen",17,Color.white);
            return;
        }
        float gap=Mathf.Max(5,Mathf.Tan(cone*Mathf.Deg2Rad)*h*.5f/Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad));
        if(focus<.96f) for(int i=-1;i<=1;i+=2) {
            Bar(x+i*gap-4,y-1,8,2,Color.white);
            Bar(x-1,y+i*gap-4,2,8,Color.white);
        }
        Bar(x-2,y-2,4,4,focus>.5f?mint:Color.white);
        if(elapsed<hit) {
            Text(x,y,"×",31,critical?coral:Color.white);
            Text(x+42*scale,y-30*scale,damage.ToString(),19,critical?coral:Color.white);
        }
        int penalty=Mathf.RoundToInt(100*Penalty(elapsed));
        if(penalty>0 && elapsed>=dashEnd) {
            Bar(24*scale,h-152*scale,268*scale,31*scale,dark);
            Text(158*scale,h-137*scale,$"TEMPO  -{penalty} %",16,coral);
        }
        if(!core && showAI && !explore) {
            for(int i=0;i<3;i++) {
                Bar(24*scale,(70+32*i)*scale,256*scale,30*scale,dark);
                Text(152*scale,(85+32*i)*scale,$"R{i+1}     {squad.Status(i)}",15,mint);
            }
        }
        if(!core && !explore && squad.Warning) {
            Bar(x-92*scale,h*.67f-17*scale,184*scale,34*scale,dark);
            Text(x,h*.67f,"AUSWEICHEN",17,coral);
        }
    }
}
