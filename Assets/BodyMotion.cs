using UnityEngine;
using System.Collections.Generic;

// Shared catalog for Unity import, EditorWindow and the in-game inspection camera.
public sealed class BodyMotion
{
    public static readonly string[] Names={
        "Idle","Walk","Sprint","Crouch","Jump","Land","Aim","Fire","Reload","Hit","Death","Plant","Defuse"
    };
    public static string[] Extra(HeroId hero)
    {
        if(hero==HeroId.Vex) return new[]{"WalkBackward","StrafeLeft","StrafeRight","CrouchIdle","CrouchWalk",
            "AirLoop","Dash","SelfHeal","Grip_Spark","Grip_Rift","Grip_Vesper72"};
        return new[]{"Harbor_Idle","WalkForward","WalkBackward","StrafeLeft","StrafeRight","Harbor_Sprint",
            "CrouchIdle","CrouchWalk","JumpStart","AirLoop","Harbor_Land",
            hero==HeroId.Lyra?"Heal_Send":"Sensor_Place",hero==HeroId.Lyra?"Guard_Pulse":"Probe_Fire",
            "Grip_Spark","Grip_Rift","Grip_Vesper72"};
    }
    public static int Layer(string name)=>name.StartsWith("Grip_")?1:
        name=="Heal_Send" || name=="Guard_Pulse" || name=="Probe_Fire"?2:0;
    readonly List<string> poses=new List<string>(Names);
    readonly RuntimeAnimatorController controller;
    readonly List<Animator> levels=new List<Animator>();
    int index;
    public string Label=>levels.Count==0 ? "Standbild" : $"{index+1:00} / {poses.Count}    {poses[index]}";

    public BodyMotion(HeroId hero)
    {
        poses.AddRange(Extra(hero));
        controller=Resources.Load<RuntimeAnimatorController>($"BodyMotion/{hero}_Body");
    }

    public void Bind(Animator animator)
    {
        if(!animator) return;
        animator.applyRootMotion=false;
        animator.enabled=controller && animator.avatar && animator.avatar.isHuman && animator.avatar.isValid;
        if(!animator.enabled) return;
        animator.runtimeAnimatorController=controller;
        // Keep hidden LODs in sync when the camera or character moves.
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        levels.Add(animator);
    }

    public void Play(int next)
    {
        index=(next+poses.Count)%poses.Count;
        var name=poses[index];
        int layer=Layer(name);
        foreach(var animator in levels) {
            for(int i=1;i<animator.layerCount;i++) animator.SetLayerWeight(i,i==layer?1:0);
            if(layer>0) animator.Play("Base Layer.Idle",0,0f);
            if(layer<animator.layerCount) animator.Play(animator.GetLayerName(layer)+"."+name,layer,0f);
        }
    }

    public void HandleKeys()
    {
        if(Input.GetKeyDown(KeyCode.LeftArrow)) Play(index-1);
        else if(Input.GetKeyDown(KeyCode.RightArrow)) Play(index+1);
        else if(Input.GetKeyDown(KeyCode.Space)) Play(index);
    }
}
