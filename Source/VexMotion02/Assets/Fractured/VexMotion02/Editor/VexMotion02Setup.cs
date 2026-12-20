using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class VexMotion02Setup
{
    const string Dir="Assets/Fractured/VexMotion02/";
    [MenuItem("Tools/Fractured/Build Vex Motion 02")]
    static void Build()
    {
        const string model="Assets/Resources/Vex/Vex.fbx";
        var avatar=AssetDatabase.LoadAllAssetsAtPath(model).OfType<Avatar>().FirstOrDefault(a=>a.isValid && a.isHuman);
        if(!avatar) throw new Exception("Configure a valid Humanoid avatar on "+model);
        var file=Dir+"Vex_Motion02.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(file);
        imp.animationType=ModelImporterAnimationType.Human;
        imp.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        imp.sourceAvatar=avatar;
        imp.importAnimation=true;
        imp.animationCompression=ModelImporterAnimationCompression.Off;
        imp.optimizeGameObjects=false;
        imp.SaveAndReimport();
        var rows=File.ReadAllLines(Dir+"Vex_Clips.csv").Skip(1).Where(l=>l.Length>0).Select(l=>l.Split(',')).GroupBy(r=>r[0]).Select(g=>g.First()).ToArray();
        var takes=imp.defaultClipAnimations;
        imp.clipAnimations=rows.Select(r=>{
            var c=takes.Single(t=>t.takeName.Split('|').Last()==r[0] || t.name.Split('|').Last()==r[0]);
            c.name=r[0];c.firstFrame=0;c.lastFrame=float.Parse(r[4],CultureInfo.InvariantCulture);
            c.loopTime=c.loopPose=r[6]=="1";
            c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;
            c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;
            if(r[7]=="AdditiveArms"){
                c.hasAdditiveReferencePose=true;c.additiveReferencePoseFrame=0;c.firstFrame=1;
            }
            return c;
        }).ToArray();
        imp.SaveAndReimport();
        var clips=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(c=>rows.Any(r=>r[0]==c.name)).ToDictionary(c=>c.name);

        if(clips.Count!=11 || clips.Values.Any(c=>!c.humanMotion)) throw new Exception("Check Humanoid import of the eleven takes.");
        const string original="Assets/Resources/BodyMotion/Vex_Body.controller";
        var source=AssetDatabase.LoadAssetAtPath<AnimatorController>(original);
        if (!source) throw new Exception("Run Tools > Fractured > Build Body Motion first.");
        var path=AssetDatabase.GenerateUniqueAssetPath(Dir+"Vex_Combined.controller");
        if(!AssetDatabase.CopyAsset(original,path)) throw new Exception("Could not copy "+original);
        AssetDatabase.ImportAsset(path);
        var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var body=ctrl.layers[0].stateMachine;
        var jump=body.states.Single(x=>x.state.name=="Jump").state;
        var land=body.states.Single(x=>x.state.name=="Land").state;
        ctrl.AddLayer("VexGrip");
        var layers=ctrl.layers;
        int idx=layers.Length-1;
        var mask=new AvatarMask();
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++){
            var p=(AvatarMaskBodyPart)i;
            mask.SetHumanoidBodyPartActive(p,p==AvatarMaskBodyPart.LeftArm || p==AvatarMaskBodyPart.RightArm ||
                p==AvatarMaskBodyPart.LeftFingers || p==AvatarMaskBodyPart.RightFingers);
        }
        AssetDatabase.CreateAsset(mask,AssetDatabase.GenerateUniqueAssetPath(Dir+"VexGrip.mask"));
        layers[idx].avatarMask=mask;
        layers[idx].defaultWeight=0;
        layers[idx].blendingMode=AnimatorLayerBlendingMode.Additive;
        ctrl.layers=layers;
        var grip=ctrl.layers[idx].stateMachine;
        int g=0,j=0;
        foreach(var row in rows){
            bool add=row[7]=="AdditiveArms";
            var sm=add?grip:body;
            int k=add?g++:j++;
            var st=sm.AddState(row[0],new Vector3(300+260*(k%3),(add?60:740)+95*(k/3),0));
            st.motion=clips[row[0]];
            if(add){st.speed=0;if(k==0)grip.defaultState=st;}
        }
        var air=body.states.Single(x=>x.state.name=="AirLoop").state;
        var up=jump.AddTransition(air);
        up.hasExitTime=true;up.exitTime=.99f;up.hasFixedDuration=true;up.duration=.025f;
        ctrl.AddParameter("VexLanded",AnimatorControllerParameterType.Trigger);
        var down=air.AddTransition(land);
        down.hasExitTime=false;down.hasFixedDuration=true;down.duration=.105f;
        down.AddCondition(AnimatorConditionMode.If,0,"VexLanded");
        EditorUtility.SetDirty(ctrl);AssetDatabase.SaveAssets();Selection.activeObject=ctrl;
        Debug.Log("Vex Motion 02 — assign the combined controller to the body Animator. Root motion off.",ctrl);
    }
}
