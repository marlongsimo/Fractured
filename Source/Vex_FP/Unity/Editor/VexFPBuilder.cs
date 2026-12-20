using UnityEditor;
using UnityEngine;
using System.Linq;
public static class VexFPBuilder
{
    const string Dir="Assets/Vex_FP/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Vex_FP_Arms_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Vex_FP")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Vex_FP_Arms.fbx");
        if(!model){Debug.LogError("Place Vex_FP in Assets/Vex_FP");return;}
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Load("BaseColor");
        mat.SetTexture("_BumpMap",Load("Normal"));
        mat.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Load("Emission"));
        mat.SetColor("_EmissionColor",Color.white*1.08f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Vex_FP.mat"));
        string file=Dir+"Models/Vex_FP_Arms_Motion.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(file);
        imp.animationType=ModelImporterAnimationType.Generic;
        imp.importAnimation=true;
        imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        imp.optimizeGameObjects=false;
        imp.animationCompression=ModelImporterAnimationCompression.Off;
        imp.SaveAndReimport();
        var take=imp.defaultClipAnimations.FirstOrDefault();
        if(take==null){Debug.LogError("No timeline found in "+file);return;}
        ModelImporterClipAnimation Clip(string name,int a,int b,bool loop=false)
        {
            return new ModelImporterClipAnimation{
                takeName=take.takeName,name=name,firstFrame=a,lastFrame=b,loopTime=loop,
                keepOriginalOrientation=true,keepOriginalPositionY=true,keepOriginalPositionXZ=true
            };
        }
        var rows=System.IO.File.ReadAllLines(Dir+"Clips.csv").Select(line=>line.Split(',')).ToArray();
        imp.clipAnimations=rows.Select(r=>Clip(r[0],int.Parse(r[1]),int.Parse(r[2]),!r[0].StartsWith("Reload")&&!r[0].StartsWith("Aim"))).ToArray();
        imp.SaveAndReimport();
        var clips=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().ToArray();
        var controller=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(Dir+"Vex_FP.controller"));
        foreach(var row in rows) {
            var clip=clips.Single(c=>c.name==row[0]);
            var state=controller.layers[0].stateMachine.AddState(clip.name);
            state.motion=clip;
            if(clip.name=="Grip_Rift")controller.layers[0].stateMachine.defaultState=state;
        }
        var root=new GameObject("Vex_FP");
        try {
            var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(file),root.transform,false);
            var nodes=obj.GetComponentsInChildren<Transform>(true);
            Vector3 Pt(string name)=>nodes.Single(t=>t.name==name).position;
            var forward=Pt("RightHand")-Pt("RightLowerArm");
            var right=Pt("RightHand")-Pt("LeftHand");
            obj.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(forward,Vector3.Cross(forward,right)))*obj.transform.rotation;
            foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                r.sharedMaterial=mat;
                r.updateWhenOffscreen=true;
            }
            var anim=obj.GetComponent<Animator>()??obj.AddComponent<Animator>();
            anim.runtimeAnimatorController=controller;
            anim.applyRootMotion=false;
            anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(root,AssetDatabase.GenerateUniqueAssetPath(Dir+"Vex_FP.prefab"));
            AssetDatabase.SaveAssets();
        }finally{Object.DestroyImmediate(root);}
    }
}
