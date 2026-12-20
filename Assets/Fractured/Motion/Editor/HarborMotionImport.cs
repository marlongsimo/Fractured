using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

// Preserve the 13 original states and their preview shortcuts. Harbor adds
// locomotion to the same base layer and two independently masked arm layers.
static class HarborMotionImport
{
    const string Grip="AdditiveArms", Gesture="UpperBody";

    static void Arms(AnimatorController controller,int index,string name,bool additive)
    {
        if(controller.layers.Length==index) controller.AddLayer(name);
        var layers=controller.layers;
        var layer=layers[index];
        if(layer.name!=name) throw new Exception($"Expected {name} at layer {index} on {controller.name}");
        string path="Assets/Fractured/Harbor/"+name+".mask";
        var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if(!mask) {
            mask=new AvatarMask();
            AssetDatabase.CreateAsset(mask,path);
        }
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) {
            var part=(AvatarMaskBodyPart)i;
            bool left=part==AvatarMaskBodyPart.LeftArm || part==AvatarMaskBodyPart.LeftFingers;
            bool right=part==AvatarMaskBodyPart.RightArm || part==AvatarMaskBodyPart.RightFingers;
            mask.SetHumanoidBodyPartActive(part,left || (additive && right));
        }
        EditorUtility.SetDirty(mask);
        layer.avatarMask=mask;
        layer.defaultWeight=0;
        layer.blendingMode=additive?AnimatorLayerBlendingMode.Additive:AnimatorLayerBlendingMode.Override;
        controller.layers=layers;
    }

    static float Number(string text)=>float.Parse(text,CultureInfo.InvariantCulture);

    public static void Build(string hero,Avatar avatar,AnimatorController controller)
    {
        bool vex=hero=="Vex";
        string prefix=vex?"Assets/Fractured/VexMotion02/Vex":$"Assets/Fractured/Harbor/{hero}/{hero}";
        string path=prefix+(vex?"_Motion02.fbx":"_Harbor.fbx");
        var importer=AssetImporter.GetAtPath(path) as ModelImporter;
        if(!importer) throw new Exception("Missing "+path);
        importer.animationType=ModelImporterAnimationType.Human;
        importer.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar=avatar;
        importer.importAnimation=true;
        importer.animationCompression=ModelImporterAnimationCompression.Off;
        importer.optimizeGameObjects=false;
        importer.SaveAndReimport();

        // Walk cycles list two foot contacts, so group rows before creating clips.
        var rows=File.ReadAllLines(prefix+"_Clips.csv").Skip(1)
            .Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>s.Split(','))
            .GroupBy(row=>row[0]).Select(group=>group.First()).ToArray();
        var expected=BodyMotion.Extra((HeroId)Enum.Parse(typeof(HeroId),hero));
        if(rows.Length!=expected.Length) throw new Exception("Unexpected take count in "+path);
        var takes=importer.defaultClipAnimations;
        importer.clipAnimations=rows.Select(row=>{
            var clip=takes.Single(t=>t.takeName.Split('|').Last()==row[0] || t.name.Split('|').Last()==row[0]);
            clip.name=row[0];
            clip.firstFrame=Number(row[2]);
            clip.lastFrame=Number(row[4]); // LastUnity includes partial frames.
            clip.loopPose=clip.loopTime=row[6]=="1";
            clip.lockRootRotation=clip.lockRootHeightY=clip.lockRootPositionXZ=true;
            clip.keepOriginalOrientation=clip.keepOriginalPositionY=clip.keepOriginalPositionXZ=true;
            if(row[7]==Grip) {
                clip.hasAdditiveReferencePose=true;
                clip.additiveReferencePoseFrame=Number(row[8]);
                clip.firstFrame=clip.additiveReferencePoseFrame+1;
            }
            return clip;
        }).ToArray();
        importer.SaveAndReimport();
        var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c=>rows.Any(row=>row[0]==c.name)).ToDictionary(c=>c.name);
        if(clips.Count!=rows.Length || clips.Values.Any(c=>!c.humanMotion))
            throw new Exception("Verify Harbor Humanoid clips on "+path);

        Arms(controller,1,Grip,true);
        if(!vex) Arms(controller,2,Gesture,false);
        int[] count={15,0,0};
        foreach(var row in rows) {
            int layer=row[7]=="Body"?0:row[7]==Grip?1:row[7]==Gesture?2:-1;
            if(layer<0) throw new Exception("Unexpected Harbor layer "+row[7]);
            string key=layer==0 && BodyMotion.Names.Contains(row[0])?"Harbor_"+row[0]:row[0];
            if(!expected.Contains(key) || BodyMotion.Layer(key)!=layer)
                throw new Exception("Unexpected state or layer in "+path+" / "+key);
            var machine=controller.layers[layer].stateMachine;
            int n=count[layer]++;
            var state=machine.states.Select(s=>s.state).SingleOrDefault(s=>s.name==key);
            if(!state) state=machine.AddState(key,new Vector3(300+260*(n%3),65+95*(n/3),0));
            state.speed=layer==1?0:1;
            state.motion=clips[row[0]];
            if(n==0) machine.defaultState=state;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
        }
        EditorUtility.SetDirty(controller);
    }
}
