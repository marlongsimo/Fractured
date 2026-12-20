using UnityEngine;

public class VesperView : MonoBehaviour
{
    public VexView vex;
    Camera world, overlay;
    Transform rig, magazine, bolt;
    Vector3 magHome, boltHome;
    float previous;
    bool pending;
    Transform view;
    WeaponEffects effects;
    int Gun => pistol ? 0 : compact!=null ? 1 : 2;
    VexArms arms;
    readonly VexArms[] armSets=new VexArms[3];
    public bool SelectHero(HeroId hero)
    {
        int id=(int)hero;
        if(armSets[id]==null) armSets[id]=VexArms.Load(view,hero);
        if(armSets[id]==null && hero!=HeroId.Vex) return false;
        arms=armSets[id];
        for(int i=0;i<armSets.Length;i++) armSets[i]?.Show(i==id);
        vex.SelectHero(hero);
        return true;
    }
    GameObject rifle;
    CompactWeaponView spark,rift,compact;
    bool pistol;
    MagazineSwap rifleSwap;
    MagazineSwap Swap=>compact!=null?compact.swap:rifleSwap;

    public void Equip(WeaponClass type)
    {
        Swap.Reset();
        pistol=type==WeaponClass.Pistol;
        bool smg=type==WeaponClass.SMG;
        if(pistol && spark==null) spark=new CompactWeaponView(rig,world.transform,false);
        if(smg && rift==null) rift=new CompactWeaponView(rig,world.transform,true);
        compact=pistol?spark:smg?rift:null;
        rifle.SetActive(compact==null);
        spark?.Show(pistol);
        rift?.Show(smg);
        effects.Reset();
        pending=false;
    }

    public void Setup(Camera eye)
    {
        world=eye;
        rig=new GameObject("Vesper View").transform;
        view=new GameObject("VEX first person").transform;
        view.SetParent(eye.transform,false);
        rig.SetParent(view,false);
        var model=Instantiate(Resources.Load<GameObject>("Vesper/Vesper72"),rig,false);
        rifle=model;
        foreach(var part in model.GetComponentsInChildren<Transform>(true)) {
            part.gameObject.layer=30;
            if(part.name=="Magazine") magazine=part;
            if(part.name=="Bolt") bolt=part;
        }
        // The magazine sits forward of the bolt. Use this axis after FBX conversion.
        Vector3 forward=Vector3.ProjectOnPlane(magazine.position-bolt.position,rig.up);
        model.transform.rotation=Quaternion.FromToRotation(forward,rig.forward)*model.transform.rotation;
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Map("Vesper_BaseColor");
        mat.SetTexture("_BumpMap",Map("Vesper_Normal"));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.SetTexture("_EmissionMap",Map("Vesper_Emission"));
        mat.SetColor("_EmissionColor",Color.white);
        mat.EnableKeyword("_EMISSION");
        foreach(var r in model.GetComponentsInChildren<Renderer>()) {
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        magHome=magazine.localPosition;
        rifleSwap=new MagazineSwap(magazine,eye.transform,2.7f);
        boltHome=bolt.localPosition;
        world.cullingMask &= ~(1<<30);
        overlay=new GameObject("Weapon Camera").AddComponent<Camera>();
        overlay.transform.SetParent(eye.transform,false);
        overlay.depth=world.depth+1;
        overlay.clearFlags=CameraClearFlags.Depth;
        overlay.cullingMask=1<<30;
        overlay.nearClipPlane=.01f;
        overlay.farClipPlane=2;
        effects=new WeaponEffects(rig,30);
        vex=gameObject.AddComponent<VexView>();
        arms=armSets[0]=VexArms.Load(view);
        vex.Setup(rig,arms==null);
        ResetPose();
    }

    Texture2D Map(string id) => Resources.Load<Texture2D>("Vesper/"+id);
    public void ResetPose() { previous=0; pending=false; effects.Reset(); Animate(0,0,0,0,0,Vector2.zero); }
    public void Show(bool value) { overlay.enabled=value; view.gameObject.SetActive(value); }
    public void Fire(float time) => pending=true;

    // Emit only after the current hero and weapon poses have been sampled.
    void Emit(float dt)
    {
        effects.MoveCases(dt);
        if(!pending) return;
        pending=false;
        Vector3 muzzle=compact!=null?compact.muzzle:new Vector3(0,.015f,.361f);
        Vector3 port=pistol?new Vector3(.02f,.064f,.025f):
            compact!=null?new Vector3(.036f,.077f,.082f):new Vector3(.04f,.04f,-.055f);
        effects.Shot(Gun,muzzle,port);
    }

    public void Animate(float time,float reloadEnd,float focus,float stride,float gait,Vector2 sway,float reloadSeconds=1.4f,CoreDeviceView device=null,float progress=0,bool defuse=false,float returnTime=0)
    {
        float elapsedPhase=reloadEnd>0?Mathf.Clamp01(1-(reloadEnd-time)/reloadSeconds):0;
        float phase=ReloadMotion.Clip(elapsedPhase);
        float tilt=Mathf.Sin(phase*Mathf.PI);
        float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.4f,phase))*
                  (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.8f,phase)));
        float dt=time-previous;
        effects.Tick(dt,Gun);
        previous=time;
        float kick=(pending?1:effects.Kick(Gun))*(1-.45f*focus);
        float slide=pending?1:effects.Slide;
        float pitch=kick*(pistol?4.7f:compact!=null?1.65f:2.65f);
        float roll=kick*(pistol?1.8f:.85f)*effects.Roll;
        float push=kick*(pistol?.025f:compact!=null?.016f:.03f);
        world.fieldOfView=65-15*focus;
        overlay.fieldOfView=62-12*focus;
        var bob=new Vector3(Mathf.Sin(stride),Mathf.Cos(stride*2),0)*(.013f*gait);
        var offset=bob+new Vector3(-sway.x,-sway.y,0)*.0018f;
        bool smg=compact!=null && !pistol;
        if(arms!=null) {
            overlay.fieldOfView=45.7f;
            // Keep the horizontal framing within the authored 16:9 envelope.
            if(overlay.aspect>16f/9) overlay.fieldOfView=Camera.HorizontalToVerticalFieldOfView(
                Camera.VerticalToHorizontalFieldOfView(45.7f,16f/9),overlay.aspect);
            float duration=defuse?CoreBreak.Defuse:CoreBreak.Plant;
            float seconds=progress*duration;
            bool panel=device!=null && seconds>=.14f;
            rig.gameObject.SetActive(!panel);
            if(panel) {
                effects.MoveCases(dt);
                Swap.Reset();
                float enter=Mathf.SmoothStep(0,1,(seconds-.14f)/.25f);
                float exit=Mathf.SmoothStep(0,1,(1-progress)*duration/.22f);
                view.localPosition=Vector3.down*(.92f*(1-enter*exit));
                view.localRotation=Quaternion.identity;
                arms.Panel(view,progress,defuse);
                device.InHands(view);
                return;
            }
            float lower=Mathf.SmoothStep(0,1,device!=null?seconds/.14f:returnTime/.35f);
            view.localPosition=offset*(1-focus)-Vector3.forward*push-Vector3.up*(lower*.44f);
            // Keep the magazine in frame during the low part of each reload.
            float lift=pistol?16:smg?26:24;
            view.localRotation=Quaternion.Euler(-pitch+lower*16-lift*tilt,-10*tilt,roll);
            Vector3 travel=arms.Pose(rig,pistol?0:smg?1:2,focus,phase);
            compact?.Animate(rig,slide,0,travel);
            if(compact==null) {
                magazine.localPosition=magHome;
                magazine.position+=rig.rotation*travel;
                bolt.localPosition=boltHome;
                bolt.position-=rig.forward*(.033f*slide);
            }
            Emit(dt);
            Swap.Animate(elapsedPhase,reloadSeconds,arms,vex);
            return;
        }
        var hip=smg?new Vector3(.138f,-.187f,.38f):pistol?new Vector3(.125f,-.115f,.355f):new Vector3(.153f,-.163f,.51f);
        var aim=compact!=null?new Vector3(-compact.sight.x,-compact.sight.y,smg?.31f:.37f):new Vector3(0,-.097f,.40f);
        var reloadPose=pistol?new Vector3(-.065f,.116f,.065f):new Vector3(-.07f,.133f,.13f);
        rig.localPosition=Vector3.Lerp(hip+offset,aim,focus)+reloadPose*tilt-Vector3.forward*push;
        rig.localRotation=Quaternion.Euler(-pitch-(pistol?10:8)*tilt,
            pistol?-10*(1-focus)-28*tilt:-9*(1-focus)-43*tilt,42*tilt+roll);
        Vector3 pull=compact!=null?compact.Animate(rig,slide,drop):Vector3.zero;
        if(smg) vex.RiftGrip(rig,phase,rift.support,rift.socket,pull);
        else vex.Reload(rig,phase,drop,pistol,pull);
        if(compact==null) {
            magazine.localPosition=magHome;
            magazine.position-=rig.up*(.22f*drop);
            bolt.localPosition=boltHome;
            bolt.position-=rig.forward*(.033f*slide);
        }
        Emit(dt);
        Swap.Animate(elapsedPhase,reloadSeconds,null,vex);
    }
}
