using UnityEngine;

public class VesperView : MonoBehaviour
{
    public VexView vex;
    Camera world, overlay;
    Transform rig, magazine, bolt;
    Vector3 magHome, boltHome;
    float lastFire;
    Transform flash;
    GameObject rifle;
    SparkView spark;
    bool pistol;

    public void Equip(WeaponClass type)
    {
        pistol=type==WeaponClass.Pistol;
        if(pistol && spark==null) spark=new SparkView(rig);
        rifle.SetActive(!pistol);
        spark?.Show(pistol);
        flash.localPosition=pistol?spark.muzzle+Vector3.forward*.039f:new Vector3(0,.022f,.41f);
        flash.localScale=pistol?new Vector3(.023f,.023f,.08f):new Vector3(.033f,.033f,.12f);
    }

    public void Setup(Camera eye)
    {
        world=eye;
        rig=new GameObject("Vesper View").transform;
        rig.SetParent(eye.transform,false);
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
        boltHome=bolt.localPosition;
        world.cullingMask &= ~(1<<30);
        overlay=new GameObject("Weapon Camera").AddComponent<Camera>();
        overlay.transform.SetParent(eye.transform,false);
        overlay.depth=world.depth+1;
        overlay.clearFlags=CameraClearFlags.Depth;
        overlay.cullingMask=1<<30;
        overlay.nearClipPlane=.015f;
        overlay.farClipPlane=2;
        flash=RangeFX.Spark(rig,new Vector3(0,.022f,.41f),new Vector3(.033f,.033f,.12f),new Color(1,.84f,.3f),30).transform;
        for(int i=0;i<4;i++) {
            var flare=RangeFX.Spark(flash,new Vector3(0,0,.1f),new Vector3(.24f,2.4f,.3f),new Color(1,.56f,.08f),30);
            flare.transform.localRotation=Quaternion.Euler(0,0,45*i);
        }
        vex=gameObject.AddComponent<VexView>();
        vex.Setup(rig);
        ResetPose();
    }

    Texture2D Map(string id) => Resources.Load<Texture2D>("Vesper/"+id);
    public void ResetPose() { lastFire=-1; Animate(0,0,0,0,0,Vector2.zero); }
    public void Show(bool value) { overlay.enabled=value; rig.gameObject.SetActive(value); }
    public void Fire(float time) => lastFire=time;

    public void Animate(float time,float reloadEnd,float focus,float stride,float gait,Vector2 sway,float reloadSeconds=1.4f)
    {
        float phase=reloadEnd>0?Mathf.Clamp01(1-(reloadEnd-time)/reloadSeconds):0;
        float tilt=Mathf.Sin(phase*Mathf.PI);
        float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.4f,phase))*
                  (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.8f,phase)));
        float kick=Mathf.Clamp01(1-(time-lastFire)/.1f);
        flash.gameObject.SetActive(time-lastFire<.049f);
        world.fieldOfView=65-15*focus;
        overlay.fieldOfView=62-12*focus;
        var bob=new Vector3(Mathf.Sin(stride),Mathf.Cos(stride*2),0)*(.013f*gait);
        var offset=bob+new Vector3(-sway.x,-sway.y,0)*.0018f;
        var hip=pistol?new Vector3(.125f,-.115f,.355f):new Vector3(.153f,-.163f,.51f);
        var aim=pistol?new Vector3(-spark.sight.x,-spark.sight.y,.37f):new Vector3(0,-.097f,.40f);
        var reloadPose=pistol?new Vector3(-.065f,.116f,.065f):new Vector3(-.07f,.133f,.13f);
        rig.localPosition=Vector3.Lerp(hip+offset,aim,focus)+reloadPose*tilt-Vector3.forward*.024f*kick;
        rig.localRotation=Quaternion.Euler(pistol?-3*kick-10*tilt:-1.7f*kick-8*tilt,
            pistol?-10*(1-focus)-28*tilt:-9*(1-focus)-43*tilt,42*tilt);
        Vector3 pull=pistol?spark.Animate(rig,kick,drop):Vector3.zero;
        vex.Reload(rig,phase,drop,pistol,pull);
        if(pistol) return;
        magazine.localPosition=magHome;
        magazine.position-=rig.up*(.22f*drop);
        bolt.localPosition=boltHome;
        bolt.position-=rig.forward*(.033f*kick);
    }
}
