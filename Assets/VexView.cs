using UnityEngine;

public sealed class VexView : MonoBehaviour
{
    Material suit;
    Transform support, hero, hand;
    Vector3 handHome;
    Vector3 home;
    Camera portrait;
    public bool Showing => portrait && portrait.enabled;

    static Texture2D Map(string id) => Resources.Load<Texture2D>("Vex/Vex_"+id);

    public void Setup(Transform rig,bool fallback)
    {
        suit=new Material(Shader.Find("Standard"));
        suit.mainTexture=Map("BaseColor");
        suit.SetTexture("_BumpMap",Map("Normal"));
        suit.EnableKeyword("_NORMALMAP");
        suit.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        suit.SetFloat("_GlossMapScale",1);
        suit.EnableKeyword("_METALLICGLOSSMAP");
        suit.SetTexture("_EmissionMap",Map("Emission"));
        suit.SetColor("_EmissionColor",Color.white*2.8f);
        suit.EnableKeyword("_EMISSION");

        if(!fallback) return;
        var grips=Instantiate(Resources.Load<GameObject>("Vex/Grips"),rig,false).transform;
        var front=grips.Find("FrontRef");
        var right=grips.Find("RightRef");
        grips.rotation=Quaternion.FromToRotation(front.position-grips.position,rig.forward)*grips.rotation;
        if(Vector3.Dot(right.position-grips.position,rig.right)<0) {
            var mirror=new GameObject("Hand axes").transform;
            mirror.SetParent(rig,false);
            grips.SetParent(mirror,true);
            mirror.localScale=new Vector3(-1,1,1);
        }
        Apply(grips,30);
        hand=grips.Find("RightGrip");
        handHome=rig.InverseTransformPoint(hand.position);
        support=grips.Find("LeftGrip");
        home=rig.InverseTransformPoint(support.position);
    }

    void Apply(Transform root,int layer)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)) {
            r.gameObject.layer=layer;
            r.sharedMaterial=suit;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public void RiftGrip(Transform rig,float phase,Vector3 supportAnchor,Vector3 socket,Vector3 pull)
    {
        float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.12f,phase))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,.8f,phase));
        hand.position=rig.TransformPoint(handHome+new Vector3(-.02f,.068f,.079f));
        // The hand meshes have their origins at the rig, not at the palm.
        var palm=Vector3.Lerp(supportAnchor,socket-Vector3.up*.055f,reach)+pull;
        support.position=rig.TransformPoint(home+new Vector3(.002f,.038f,-.218f)+palm);
    }

    public void Reload(Transform rig,float phase,float drop,bool pistol,Vector3 displacement)
    {
        float grip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.15f,phase))*
                   Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,.8f,phase));
        hand.position=rig.TransformPoint(handHome+(pistol?new Vector3(-.02f,.068f,.079f):Vector3.zero));
        if(pistol) {
            support.position=rig.TransformPoint(home+new Vector3(.017f,.043f,-.2f)
                +new Vector3(0,-.025f,.012f)*grip+displacement);
            return;
        }
        support.position=rig.TransformPoint(home+new Vector3(.009f,-.062f,-.145f)*grip
            -Vector3.up*(.22f*drop));
    }

    ShieldCells cells;
    public void Shield(int tier,int points) {
        if(!cells) return;
        cells.gameObject.SetActive(tier>0);
        cells.SetPoints(points);
    }
    public void Toggle()
    {
        if(!portrait) {
            hero=Instantiate(Resources.Load<GameObject>("Vex/Vex")).transform;
            hero.position=new Vector3(0,100,0);
            Apply(hero,29);
            Transform foot=null,toes=null;
            foreach(var bone in hero.GetComponentsInChildren<Transform>()) {
                if(bone.name=="LeftFoot") foot=bone;
                if(bone.name=="LeftToes") toes=bone;
            }
            if(foot && toes)
                hero.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(toes.position-foot.position,Vector3.up),Vector3.back)*hero.rotation;
            Transform chest=hero;
            foreach(var bone in hero.GetComponentsInChildren<Transform>())
                if(bone.name=="UpperChest") chest=bone;
            cells=ShieldMount.Attach(chest,hero.position+new Vector3(0,1.389f,.184588f),Vector3.forward,29);
            portrait=new GameObject("VEX Preview").AddComponent<Camera>();
            portrait.enabled=false;
            portrait.transform.position=hero.position+new Vector3(0,.93f,-3.1f);
            portrait.fieldOfView=42;
            portrait.cullingMask=1<<29;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=new Color(.07f,.13f,.19f);
            portrait.depth=100;
        }
        portrait.enabled=!portrait.enabled;
        hero.gameObject.SetActive(portrait.enabled);
    }

    public void RotateHero()
    {
        hero.Rotate(Vector3.up,Input.GetAxisRaw("Horizontal")*100*Time.deltaTime,Space.World);
    }
}
