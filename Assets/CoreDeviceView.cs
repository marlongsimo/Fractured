using UnityEngine;
using System.Linq;

public sealed class CoreDeviceView
{
    readonly CoreTimeline timeline=new CoreTimeline();
    readonly AnimationClip take;
    readonly GameObject model;
    readonly Transform audio;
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
        foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial=mat;
        audio=model.GetComponentsInChildren<Transform>().First(t=>t.name=="Audio_Origin");
        model.SetActive(false);
    }

    public void Sync(CoreBreak match)
    {
        float time=timeline.Sample(match);
        model.SetActive(time>=0);
        if(time<0) return;
        var site=CoreBreak.Sites[timeline.Site];
        if(take) take.SampleAnimation(model,time);
        model.transform.position=new Vector3(site.X,0,site.Y);
    }
}
