using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class FracturedMotionSetup
{
    const string Dir = "Assets/Fractured/Motion/";
    const string Generated = "Assets/Resources/BodyMotion";
    [MenuItem("Tools/Fractured/Build Body Motion")]
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder(Generated))
            AssetDatabase.CreateFolder("Assets/Resources","BodyMotion");
        foreach (var hero in new[] {"Vex","Lyra","Pulse"}) Setup(hero);
        AssetDatabase.SaveAssets();
    }
    static void Setup(string hero)
    {
        string model = hero=="Vex" ? "Assets/Resources/Vex/Vex.fbx" : $"Assets/Resources/{hero}Rig/Models/{hero}.fbx";
        var body=AssetImporter.GetAtPath(model) as ModelImporter;
        if(!body) throw new Exception("Missing "+model);
        if(body.optimizeGameObjects || body.animationType!=ModelImporterAnimationType.Human || body.avatarSetup!=ModelImporterAvatarSetup.CreateFromThisModel) {
            body.animationType=ModelImporterAnimationType.Human;
            body.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            body.optimizeGameObjects=false;
            body.SaveAndReimport();
        }
        var Names=BodyMotion.Names;
        var avatar=AssetDatabase.LoadAllAssetsAtPath(model).OfType<Avatar>().FirstOrDefault(a=>a.isValid && a.isHuman);
        if(!avatar) throw new Exception("Configure a valid Humanoid avatar first on "+model);
        string file=Dir+hero+"_Motion.fbx";
        var imp=AssetImporter.GetAtPath(file) as ModelImporter;
        if(!imp) throw new Exception("Missing "+file);
        imp.importAnimation=true;
        imp.animationType=ModelImporterAnimationType.Human;
        imp.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        imp.sourceAvatar=avatar;
        imp.animationCompression=ModelImporterAnimationCompression.Off;
        imp.SaveAndReimport();
        var takes=imp.defaultClipAnimations;
        var settings=Names.Select(name=>{
            var c=takes.SingleOrDefault(t=>t.takeName.Split('|').Last()==name || t.name.Split('|').Last()==name);
            if(c==null) throw new Exception("Missing take "+name+" in "+file);
            c.name=name;
            c.loopTime=name=="Idle" || name=="Walk" || name=="Sprint";
            c.loopPose=c.loopTime;
            c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
            return c;
        }).ToArray();
        imp.clipAnimations=settings;
        imp.SaveAndReimport();
        var clips=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(c=>Names.Contains(c.name)).ToDictionary(c=>c.name);
        if(clips.Count!=Names.Length || clips.Values.Any(c=>!c.humanMotion)) throw new Exception("Verify Humanoid import and clip names on "+file);
        string path=$"{Generated}/{hero}_Body.controller";
        var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!ctrl) ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm=ctrl.layers[0].stateMachine;
        for(int i=0;i<Names.Length;i++){
            string key=Names[i];
            var state=sm.states.Select(child=>child.state).SingleOrDefault(item=>item.name==key);
            if(!state) state=sm.AddState(key,new Vector3(300+i%3*260,65+i/3*95,0));
            state.motion=clips[key];
            EditorUtility.SetDirty(state);
            if(i==0) sm.defaultState=state;
        }
        if(hero=="Lyra" || hero=="Pulse") HarborMotionImport.Build(hero,avatar,ctrl);
        EditorUtility.SetDirty(sm);
        EditorUtility.SetDirty(ctrl);
        Debug.Log($"{hero} — {ctrl.animationClips.Length} Humanoid clips in {path}",ctrl);
    }
}
