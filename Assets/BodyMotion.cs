using UnityEngine;
using System.Collections.Generic;

// Shared catalog for Unity import, EditorWindow and the in-game inspection camera.
public sealed class BodyMotion
{
    public static readonly string[] Names={
        "Idle","Walk","Sprint","Crouch","Jump","Land","Aim","Fire","Reload","Hit","Death","Plant","Defuse"
    };
    readonly RuntimeAnimatorController controller;
    readonly List<Animator> levels=new List<Animator>();
    int index;
    public string Label=>levels.Count==0 ? "Standbild" : $"{index+1:00} / {Names.Length}    {Names[index]}";

    public BodyMotion(HeroId hero)
    {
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
        index=(next+Names.Length)%Names.Length;
        int state=Animator.StringToHash("Base Layer."+Names[index]);
        foreach(var animator in levels) animator.Play(state,0,0f);
    }

    public void HandleKeys()
    {
        if(Input.GetKeyDown(KeyCode.LeftArrow)) Play(index-1);
        else if(Input.GetKeyDown(KeyCode.RightArrow)) Play(index+1);
        else if(Input.GetKeyDown(KeyCode.Space)) Play(index);
    }
}
