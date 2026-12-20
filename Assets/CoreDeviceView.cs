using UnityEngine;
using System.Linq;

public sealed class CoreDeviceView
{
    readonly CoreTimeline timeline=new CoreTimeline();
    readonly AnimationClip take;
    readonly GameObject model;
    readonly Transform audio,panel;
    readonly Quaternion home,face;
    readonly MeshRenderer[] meshes;
    bool held;
    public Vector3 Position=>model.transform.position+Vector3.up*.43f;
    public Vector3 AudioPosition=>audio.position;

    public CoreDeviceView(Transform arena)
    {
        const string path="Core/Models/Core_Device_Animated";
        take=Resources.LoadAll<AnimationClip>(path).FirstOrDefault(c=>!c.name.StartsWith("__preview__") && c.length>=9.99f);
        if(!take) Debug.LogWarning("Core timeline unavailable. Using static Core Device.");
        var prefab=Resources.Load<GameObject>(take?path:"Core/Models/Core_Device");
        model=Object.Instantiate(prefab,arena,false);
        var animation=model.GetComponent<Animation>();
        if(animation) animation.enabled=false;
        var animator=model.GetComponent<Animator>();
        if(animator) animator.enabled=false;
        var mat=AtlasMaterial.Create("Core/Textures/Core_Device",1.08f);
        meshes=model.GetComponentsInChildren<MeshRenderer>();
        foreach(var renderer in meshes) renderer.sharedMaterial=mat;
        home=model.transform.rotation;
        panel=model.GetComponentsInChildren<Transform>().First(t=>t.name=="UsePoint");
        face=Quaternion.FromToRotation(Vector3.ProjectOnPlane(panel.position-model.transform.position,Vector3.up),Vector3.back)*home;
        audio=model.GetComponentsInChildren<Transform>().First(t=>t.name=="Audio_Origin");
        model.SetActive(false);
    }

    // The local game has a single viewer. Reuse the sampled device, keeping
    // all match logic and the world-space warning sound at the actual site.
    public void InHands(Transform view)
    {
        if(!held) foreach(var mesh in meshes) {
            mesh.gameObject.layer=30;
            mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        held=true;
        model.transform.rotation=view.rotation*face;
        model.transform.position+=view.TransformPoint(0,-.04f,.51f)-panel.position;
    }

    public void Sync(CoreBreak match)
    {
        if(held) {
            model.transform.rotation=home;
            if(match.User!=0) {
                foreach(var mesh in meshes) {
                    mesh.gameObject.layer=0;
                    mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                }
                held=false;
            }
        }
        float time=timeline.Sample(match);
        model.SetActive(time>=0);
        if(time<0) return;
        var site=CoreBreak.Sites[timeline.Site];
        if(take) take.SampleAnimation(model,time);
        model.transform.position=new Vector3(site.X,0,site.Y);
    }
}
