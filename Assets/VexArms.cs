using System.Linq;
using UnityEngine;

// Sample the original 30 fps timeline at gameplay time, including the two
// animated empties that sit beside the skeleton. No independent animator clock.
public sealed class VexArms
{
    public void Show(bool value)=>axes.gameObject.SetActive(value);
    readonly GameObject model;
    readonly AnimationClip take;
    readonly Transform socket,target,axes,right,left,index,grip,hand;
    readonly Transform[] finger;
    readonly Quaternion[] open;
    readonly Transform[] leftDigits;
    readonly Quaternion[] relaxed;
    public Transform SupportWrist=>grip;
    readonly Quaternion rest;
    readonly Vector3[] magHome=new Vector3[3];
    // Grip, aim start/end and reload start/end from Source/Vex_FP/Clips.csv.
    static readonly int[,] frames={{15,20,26,27,75},{76,81,87,88,142},{143,148,155,156,216}};
    public static VexArms Load(Transform view,HeroId hero=HeroId.Vex)
    {
        string path=hero!=HeroId.Vex?$"{hero}Rig/Models/{hero}_FP_Arms_Motion":"Vex_FP/Models/Vex_FP_Arms_Motion";
        var clip=Resources.LoadAll<AnimationClip>(path).FirstOrDefault(c=>!c.name.StartsWith("__preview__") && c.length>=7.19f);
        if(clip) return new VexArms(view,clip,path,hero);
        Debug.LogWarning("Missing arm animation: "+path);
        return null;
    }

    VexArms(Transform view,AnimationClip clip,string path,HeroId hero)
    {
        take=clip;
        axes=new GameObject(hero+" motion axes").transform;
        axes.SetParent(view,false);
        model=Object.Instantiate(Resources.Load<GameObject>(path),axes,false);
        var animator=model.GetComponent<Animator>();
        if(animator) { animator.applyRootMotion=false; animator.enabled=false; }
        var bones=model.GetComponentsInChildren<Transform>(true);
        Transform Find(string name)=>bones.Single(b=>b.name==name);
        socket=Find("WeaponSocket");target=Find("MagazineTarget");
        right=Find("RightLowerArm");left=Find("LeftLowerArm");grip=Find("LeftHand");hand=Find("RightHand");
        finger=new[]{Find("RightIndexProximal"),Find("RightIndexIntermediate"),Find("RightIndexDistal")};
        index=finger[2];
        var mat=hero!=HeroId.Vex?AtlasMaterial.Create($"{hero}Rig/Textures/{hero}",1.55f):AtlasMaterial.Create("Vex_FP/Textures/Vex_FP_Arms",1.08f);
        foreach(var part in bones) part.gameObject.layer=30;
        foreach(var r in model.GetComponentsInChildren<Renderer>(true)) {
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
        }
        Sample(0);
        leftDigits=bones.Where(b=>b!=grip && b.IsChildOf(grip)).ToArray();
        relaxed=leftDigits.Select(b=>b.localRotation).ToArray();
        open=finger.Select(b=>b.localRotation).ToArray();
        Sample(frames[0,0]);
        // Account for handedness applied by the FBX importer. The authored
        // Spark grip lies right of, below and in front of the camera.
        var pos=view.InverseTransformPoint(socket.position);
        axes.localScale=new Vector3(Mathf.Sign(pos.x),-Mathf.Sign(pos.y),Mathf.Sign(pos.z));
        rest=SocketRotation(view);
        for(int i=0;i<3;i++) {
            Sample(frames[i,0]);
            magHome[i]=view.InverseTransformVector(target.position-socket.position);
        }
    }
    void Sample(float frame)=>take.SampleAnimation(model,frame/30f);
    Quaternion SocketRotation(Transform view) {
        var basis=view.worldToLocalMatrix*socket.localToWorldMatrix;
        return Quaternion.LookRotation(basis.MultiplyVector(Vector3.forward),basis.MultiplyVector(Vector3.up));
    }

    public Vector3 Pose(Transform rig,int i,float focus,float reload)
    {
        int start=reload>0?3:1;
        float frame=Mathf.Lerp(frames[i,start],frames[i,start+1],reload>0?reload:focus);
        Sample(reload<=0 && focus<=0?frames[i,0]:frame);
        var view=rig.parent;
        rig.localRotation=SocketRotation(view)*Quaternion.Inverse(rest);
        rig.localPosition=view.InverseTransformPoint(socket.position);
        if(i==2) rig.localPosition+=rig.localRotation*new Vector3(0,.073f,.116f);
        if(reload<=0) return Vector3.zero;
        var relative=Quaternion.Inverse(rig.localRotation)*view.InverseTransformVector(target.position-socket.position);
        return relative-magHome[i];
    }

    public void ReachMagazine(Vector3 goal,Quaternion turn,float release,Vector3 pole,float weight)
    {
        Reach(left,grip,goal,pole,weight);
        grip.rotation=turn*grip.rotation;
        if(release<=0) return;
        for(int i=0;i<leftDigits.Length;i++)
            leftDigits[i].localRotation=Quaternion.Slerp(leftDigits[i].localRotation,relaxed[i],release);
    }

    public void Panel(Transform view,float progress,bool defuse)
    {
        // MagazineGrip supplies bent elbows and a supporting left hand.
        // Extend just the right index using the authored Open pose.
        Sample(10);
        for(int j=0;j<open.Length;j++) finger[j].localRotation=open[j];
        float tap=Mathf.Pow(Mathf.Sin(progress*Mathf.PI*(defuse?5:3)),4);
        var point=view.TransformPoint(.028f*Mathf.Sin(progress*11),-.04f,.465f+.031f*tap);
        // Approach from the right so the wrist leaves the display unobstructed.
        Vector3 aim=view.TransformVector(-.09f,.055f,.11f);
        hand.rotation=Quaternion.FromToRotation(index.position-hand.position,aim)*hand.rotation;
        Reach(right,hand,point+hand.position-index.position);
        Reach(left,grip,view.TransformPoint(-.18f,-.098f,.464f));
    }

    // Two-bone reach preserving the sampled elbow plane and palm orientation.
    static void Reach(Transform elbow,Transform wrist,Vector3 goal,Vector3 pole=default(Vector3),float weight=0)
    {
        Transform shoulder=elbow.parent;
        Quaternion palm=wrist.rotation;
        Vector3 upper=elbow.position-shoulder.position;
        Vector3 ray=goal-shoulder.position;
        float a=upper.magnitude,b=(wrist.position-elbow.position).magnitude;
        float d=Mathf.Clamp(ray.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
        float along=(d*d+a*a-b*b)/(2*d);
        Vector3 side=Vector3.ProjectOnPlane(upper,ray).normalized;
        // The wrist crosses the sampled elbow line on the way to the belt.
        // Steer the elbow out and down to avoid a sudden flip into the camera.
        if(weight>0) side=Vector3.Slerp(side,Vector3.ProjectOnPlane(pole,ray).normalized,weight).normalized;
        Vector3 joint=ray.normalized*along+side*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        shoulder.rotation=Quaternion.FromToRotation(upper,joint)*shoulder.rotation;
        elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,goal-elbow.position)*elbow.rotation;
        wrist.rotation=palm;
    }
}
