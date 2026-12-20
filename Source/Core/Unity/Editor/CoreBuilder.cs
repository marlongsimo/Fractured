using UnityEditor;
using UnityEngine;
using System.Linq;
public static class CoreBuilder
{
    const string Dir="Assets/Core/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Core_Device_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Core")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Core_Device.fbx");
        if(!model){Debug.LogError("Place Core in Assets/Core");return;}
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
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Core.mat"));
        string file=Dir+"Models/Core_Device_Animated.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(file);
        imp.animationType=ModelImporterAnimationType.Generic;
        imp.importAnimation=true;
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
        imp.clipAnimations=new[]{Clip("Plant",0,60),Clip("ActiveLoop",60,120,true),Clip("Defuse",120,240),Clip("Cancel",240,300)};
        imp.SaveAndReimport();
        foreach(var id in new[]{"Core_Device","Core_Device_Animated"})
        {
            var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/"+id+".fbx"));
            try{
                obj.name=id;
                foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=mat;
                var panel=obj.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="UsePoint");
                var f=Vector3.ProjectOnPlane(panel.position-obj.transform.position,Vector3.up);
                if(f.sqrMagnitude>0.0001f) obj.transform.rotation=Quaternion.FromToRotation(f.normalized,Vector3.forward)*obj.transform.rotation;
                Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(obj,AssetDatabase.GenerateUniqueAssetPath(Dir+id+".prefab"));
            }finally{Object.DestroyImmediate(obj);}
        }
    }
}
