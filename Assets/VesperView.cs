using UnityEngine;

public class VesperView : MonoBehaviour
{
    public VexView vex;
    Camera world, overlay;
    Transform rig, magazine, bolt;
    Vector3 magHome, boltHome;
    float lastFire;
    Transform flash,view;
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
        flash.localPosition=compact!=null?compact.muzzle+Vector3.forward*.039f:new Vector3(0,.022f,.41f);
        flash.localScale=pistol?new Vector3(.023f,.023f,.08f):new Vector3(.033f,.033f,.12f);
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
        flash=RangeFX.Spark(rig,new Vector3(0,.022f,.41f),new Vector3(.033f,.033f,.12f),new Color(1,.84f,.3f),30).transform;
        for(int i=0;i<4;i++) {
            var flare=RangeFX.Spark(flash,new Vector3(0,0,.1f),new Vector3(.24f,2.4f,.3f),new Color(1,.56f,.08f),30);
            flare.transform.localRotation=Quaternion.Euler(0,0,45*i);
        }
        vex=gameObject.AddComponent<VexView>();
        arms=armSets[0]=VexArms.Load(view);
        vex.Setup(rig,arms==null);
        ResetPose();
    }

    Texture2D Map(string id) => Resources.Load<Texture2D>("Vesper/"+id);
    public void ResetPose() { lastFire=-1; Animate(0,0,0,0,0,Vector2.zero); }
    public void Show(bool value) { overlay.enabled=value; view.gameObject.SetActive(value); }
    public void Fire(float time) => lastFire=time;

    public void Animate(float time,float reloadEnd,float focus,float stride,float gait,Vector2 sway,float reloadSeconds=1.4f,CoreDeviceView device=null,float progress=0,bool defuse=false,float returnTime=0)
    {
        float elapsedPhase=reloadEnd>0?Mathf.Clamp01(1-(reloadEnd-time)/reloadSeconds):0;
        float phase=ReloadMotion.Clip(elapsedPhase);
        float tilt=Mathf.Sin(phase*Mathf.PI);
        float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.4f,phase))*
                  (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.8f,phase)));
        float kick=Mathf.Clamp01(1-(time-lastFire)/.1f);
        flash.gameObject.SetActive(time-lastFire<.049f);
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
            view.localPosition=offset*(1-focus)-Vector3.forward*.018f*kick-Vector3.up*(lower*.44f);
            // Keep the magazine in frame during the low part of each reload.
            float lift=pistol?16:smg?26:24;
            view.localRotation=Quaternion.Euler(-1.3f*kick+lower*16-lift*tilt,-10*tilt,0);
            Vector3 travel=arms.Pose(rig,pistol?0:smg?1:2,focus,phase);
            compact?.Animate(rig,smg?Mathf.Clamp01(1-(time-lastFire)/.07f):kick,0,travel);
            if(compact==null) {
                magazine.localPosition=magHome;
                magazine.position+=rig.rotation*travel;
                bolt.localPosition=boltHome;
                bolt.position-=rig.forward*(.033f*kick);
            }
            Swap.Animate(elapsedPhase,reloadSeconds,arms,vex);
            return;
        }
        var hip=smg?new Vector3(.138f,-.187f,.38f):pistol?new Vector3(.125f,-.115f,.355f):new Vector3(.153f,-.163f,.51f);
        var aim=compact!=null?new Vector3(-compact.sight.x,-compact.sight.y,smg?.31f:.37f):new Vector3(0,-.097f,.40f);
        var reloadPose=pistol?new Vector3(-.065f,.116f,.065f):new Vector3(-.07f,.133f,.13f);
        rig.localPosition=Vector3.Lerp(hip+offset,aim,focus)+reloadPose*tilt-Vector3.forward*.024f*kick;
        rig.localRotation=Quaternion.Euler(pistol?-3*kick-10*tilt:-1.7f*kick-8*tilt,
            pistol?-10*(1-focus)-28*tilt:-9*(1-focus)-43*tilt,42*tilt);
        Vector3 pull=compact!=null?compact.Animate(rig,smg?Mathf.Clamp01(1-(time-lastFire)/.07f):kick,drop):Vector3.zero;
        if(smg) vex.RiftGrip(rig,phase,rift.support,rift.socket,pull);
        else vex.Reload(rig,phase,drop,pistol,pull);
        if(compact==null) {
            magazine.localPosition=magHome;
            magazine.position-=rig.up*(.22f*drop);
            bolt.localPosition=boltHome;
            bolt.position-=rig.forward*(.033f*kick);
        }
        Swap.Animate(elapsedPhase,reloadSeconds,null,vex);
    }
}
