using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class PulseHarborSetup
{
    const string Dir="Assets/Fractured/Harbor/Pulse/";
    [MenuItem("Tools/Fractured/Harbor/Build Pulse")]
    static void Build()
    {
        const string model="Assets/Resources/PulseRig/Models/Pulse.fbx";
        var avatar=AssetDatabase.LoadAllAssetsAtPath(model).OfType<Avatar>().FirstOrDefault(a=>a.isValid && a.isHuman);
        if(!avatar) throw new Exception("Configure a valid Humanoid avatar on "+model);
        var file=Dir+"Pulse_Harbor.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(file);
        imp.animationType=ModelImporterAnimationType.Human;
        imp.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        imp.sourceAvatar=avatar;
        imp.importAnimation=true;
        imp.animationCompression=ModelImporterAnimationCompression.Off;
        imp.optimizeGameObjects=false;
        imp.SaveAndReimport();
        var rows=File.ReadAllLines(Dir+"Pulse_Clips.csv").Skip(1).Where(l=>l.Length>0).Select(l=>l.Split(',')).GroupBy(r=>r[0]).Select(g=>g.First()).ToArray();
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
        if(clips.Count!=16) throw new Exception("Expected 16 clips in "+file);
        var ctrl=AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(Dir+"Pulse_Harbor.controller"));
        foreach(var label in new[]{"AdditiveArms","UpperBody"}){
            ctrl.AddLayer(label);
            var layers=ctrl.layers;var layer=layers[layers.Length-1];
            layer.defaultWeight=0;
            layer.blendingMode=label=="AdditiveArms"?AnimatorLayerBlendingMode.Additive:AnimatorLayerBlendingMode.Override;
            var mask=new AvatarMask();
            for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++){
                var p=(AvatarMaskBodyPart)i;
                bool on=p==AvatarMaskBodyPart.LeftArm || p==AvatarMaskBodyPart.LeftFingers;
                if(label=="AdditiveArms") on|=p==AvatarMaskBodyPart.RightArm || p==AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(p,on);
            }
            AssetDatabase.CreateAsset(mask,AssetDatabase.GenerateUniqueAssetPath(Dir+label+".mask"));
            layer.avatarMask=mask;ctrl.layers=layers;
        }
        int[] count={0,0,0};
        foreach(var row in rows){
            int i=row[7]=="Body"?0:row[7]=="AdditiveArms"?1:2;
            var layer=ctrl.layers[i];var sm=layer.stateMachine;int j=count[i]++;
            var st=sm.AddState(row[0],new Vector3(300+250*(j%3),60+80*(j/3),0));
            st.motion=clips[row[0]];
            if(i==1) st.speed=0;
            if(j==0) sm.defaultState=st;
        }
        EditorUtility.SetDirty(ctrl);AssetDatabase.SaveAssets();Selection.activeObject=ctrl;
    }
}
