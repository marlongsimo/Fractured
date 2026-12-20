using UnityEditor;
using UnityEngine;
using System.Linq;
public static class PulseRigBuilder
{
    const string Dir="Assets/PulseRig/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Pulse_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Pulse Rig")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Pulse_FP_Arms.fbx");
        if(!model){Debug.LogError("Place PulseRig in Assets/PulseRig");return;}
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Load("BaseColor");
        mat.SetTexture("_BumpMap",Load("Normal"));
        mat.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Load("Emission"));
        mat.SetColor("_EmissionColor",Color.white*1.55f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Pulse_FP.mat"));
        Load("TeamMask");
        BuildBody(mat);
        string file=Dir+"Models/Pulse_FP_Arms_Motion.fbx";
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
        var controller=UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(Dir+"Pulse_FP.controller"));
        foreach(var row in rows) {
            var clip=clips.Single(c=>c.name==row[0]);
            var state=controller.layers[0].stateMachine.AddState(clip.name);
            state.motion=clip;
            if(clip.name=="Grip_Rift")controller.layers[0].stateMachine.defaultState=state;
        }
        var root=new GameObject("Pulse_FP");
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
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(root,AssetDatabase.GenerateUniqueAssetPath(Dir+"Pulse_FP.prefab"));
            AssetDatabase.SaveAssets();
        }finally{Object.DestroyImmediate(root);}
    }

    static void BuildBody(Material mat)
    {
        string Model(int i)=>Dir+"Models/Pulse"+(i==0?"":"_LOD"+i)+".fbx";
        for(int i=0;i<3;i++){
            var imp=(ModelImporter)AssetImporter.GetAtPath(Model(i));
            imp.animationType=ModelImporterAnimationType.Human;
            imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            imp.optimizeGameObjects=false;
            imp.SaveAndReimport();
        }
        var body=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model(0)));
        try{
            body.name="Pulse";
            var anim=body.GetComponent<Animator>();
            if(!anim || !anim.avatar || !anim.avatar.isValid || !anim.avatar.isHuman)Debug.LogWarning("Check Pulse > Rig > Configure. Verify T-pose and fingers.");
            if(anim)anim.applyRootMotion=false;
            var nodes=body.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            var lods=new LOD[3];
            for(int i=0;i<3;i++){
                var src=i==0?body:Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model(i)));
                try{
                    var meshes=src.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    foreach(var r in meshes){
                        r.sharedMaterial=mat;
                        if(i==0)continue;
                        r.bones=r.bones.Select(t=>nodes[t.name]).ToArray();
                        if(r.rootBone)r.rootBone=nodes[r.rootBone.name];
                        var parent=r.transform.parent;
                        var target=parent==src.transform?body.transform:nodes[parent.name];
                        r.transform.SetParent(target,false);
                        r.name+="_LOD"+i;
                    }
                    lods[i]=new LOD(new float[]{.42f,.18f,.008f}[i],meshes);
                }finally{if(i!=0)Object.DestroyImmediate(src);}
            }
            var group=body.GetComponent<LODGroup>()??body.AddComponent<LODGroup>();
            group.SetLODs(lods);group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(body,AssetDatabase.GenerateUniqueAssetPath(Dir+"Pulse.prefab"));
        }finally{Object.DestroyImmediate(body);}
    }
}
