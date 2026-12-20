using UnityEngine;

public sealed class VexView : MonoBehaviour
{
    Material suit;
    Transform support, hero, hand, fallbackGrips;
    public Transform SupportWrist=>support;
    HeroId selected;
    bool lyra=>selected==HeroId.Lyra;
    readonly Transform[] previews=new Transform[3];
    readonly ShieldCells[] shields=new ShieldCells[3];
    LyraDroneView companion;
    Transform dock;
    readonly BodyMotion[] motions=new BodyMotion[3];
    BodyMotion CurrentMotion=>motions[(int)selected];
    public string PoseName=>CurrentMotion?.Label ?? "Standbild";
    public void SelectHero(HeroId heroId)
    {
        selected=heroId;
        if(fallbackGrips) fallbackGrips.gameObject.SetActive(selected==HeroId.Vex);
    }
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
        fallbackGrips=grips;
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
    void BuildPreview(int slot)
    {
        var root=new GameObject(selected.ToString()).transform;
        root.position=new Vector3(0,100,0);
        previews[slot]=root;
        bool lod=selected!=HeroId.Vex;
        var material=lod?AtlasMaterial.Create($"{selected}Rig/Textures/{selected}",1.55f):suit;
        var levels=new LOD[lod?3:1];
        var motion=new BodyMotion(selected);
        motions[slot]=motion;
        float[] cutoffs={.42f,.18f,.008f};
        for(int i=0;i<levels.Length;i++) {
            var path=lod?$"{selected}Rig/Models/{selected}"+(i==0?"":"_LOD"+i):"Vex/Vex";
            var model=Instantiate(Resources.Load<GameObject>(path),root,false).transform;
            var animator=model.GetComponent<Animator>();
            motion.Bind(animator);
            var parts=model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)=>System.Array.Find(parts,t=>t.name==name);
            var foot=Find("LeftFoot");
            var toes=Find("LeftToes");
            var socket=Find("ShieldSocket");
            Vector3 back=socket?socket.position-model.position:foot && toes?foot.position-toes.position:Vector3.forward;
            model.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(back,Vector3.up),Vector3.forward)*model.rotation;
            var meshes=model.GetComponentsInChildren<Renderer>(true);
            foreach(var r in meshes) {
                r.gameObject.layer=29;
                r.sharedMaterial=material;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            levels[i]=new LOD(cutoffs[i],meshes);
            if(i!=0) continue;
            var chest=Find("UpperChest");
            shields[slot]=ShieldMount.Attach(socket?socket:chest?chest:model,
                socket?socket.position:root.position+new Vector3(0,1.389f,.184588f),Vector3.forward,29);
            if(lyra) dock=Find("DroneSocket");
        }
        if(lod) {
            var group=root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
            if(lyra) companion=new LyraDroneView(root,29);
        }
    }

    public void Toggle()
    {
        if(Showing) {
            portrait.enabled=false;
            hero.gameObject.SetActive(false);
            return;
        }
        int slot=(int)selected;
        if(!previews[slot]) BuildPreview(slot);
        hero=previews[slot];
        cells=shields[slot];
        hero.gameObject.SetActive(true);
        CurrentMotion.Play(0);
        if(!portrait) {
            portrait=new GameObject("Hero Preview").AddComponent<Camera>();
            portrait.fieldOfView=42;
            portrait.cullingMask=1<<29;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=new Color(.07f,.13f,.19f);
            portrait.depth=100;
        }
        portrait.transform.position=hero.position+new Vector3(0,lyra?.87f:.93f,-3.1f);
        portrait.enabled=true;
        UpdateCompanion();
    }

    void UpdateCompanion()
    {
        if(!lyra) return;
        var point=dock?dock.position:hero.TransformPoint(.357f,1.52f,.069f);
        float side=Mathf.Sign(hero.InverseTransformPoint(point).x);
        point+=hero.right*(.16f*side)+Vector3.up*(.08f+.024f*Mathf.Sin(Time.time*3));
        companion.Show(true);
        companion.Pose(point,hero.rotation*Quaternion.Euler(0,180,0),Time.time,false,null);
    }

    public void RotateHero()
    {
        CurrentMotion.HandleKeys();
        hero.Rotate(Vector3.up,Input.GetAxisRaw("Horizontal")*100*Time.deltaTime,Space.World);
        UpdateCompanion();
    }
}
