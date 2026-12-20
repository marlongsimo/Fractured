using UnityEngine;

public class VesperView : MonoBehaviour
{
    public VexView vex;
    Camera world, overlay;
    Transform rig, magazine, bolt;
    Vector3 magHome, boltHome;
    float lastFire, focus;

    public void Setup(Camera eye)
    {
        world=eye;
        rig=new GameObject("Vesper View").transform;
        rig.SetParent(eye.transform,false);
        var model=Instantiate(Resources.Load<GameObject>("Vesper/Vesper72"),rig,false);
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
        vex=gameObject.AddComponent<VexView>();
        vex.Setup(rig);
        ResetPose();
    }

    Texture2D Map(string id) => Resources.Load<Texture2D>("Vesper/"+id);
    public void ResetPose() { lastFire=-1; focus=0; Animate(0,0,false); }
    public void Fire(float time) => lastFire=time;

    public void Animate(float time,float reloadEnd,bool zoom)
    {
        float phase=reloadEnd>0?Mathf.Clamp01(1-(reloadEnd-time)/1.4f):0;
        float tilt=Mathf.Sin(phase*Mathf.PI);
        float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.4f,phase))*
                  (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.8f,phase)));
        float kick=Mathf.Clamp01(1-(time-lastFire)/.1f);
        focus=Mathf.MoveTowards(focus,zoom && reloadEnd==0?1:0,Time.deltaTime*6);
        world.fieldOfView=65-15*focus;
        overlay.fieldOfView=62-7*focus;
        rig.localPosition=Vector3.Lerp(new Vector3(.163f,-.193f,.54f),new Vector3(0,-.128f,.52f),focus)
                          +new Vector3(-.055f,.065f,.06f)*tilt-Vector3.forward*.024f*kick;
        rig.localRotation=Quaternion.Euler(-2*kick-12*tilt,-5*(1-focus)-26*tilt,52*tilt);
        vex.Reload(rig,phase,drop);
        magazine.localPosition=magHome;
        magazine.position-=rig.up*(.22f*drop);
        bolt.localPosition=boltHome;
        bolt.position-=rig.forward*(.033f*kick);
    }
}
