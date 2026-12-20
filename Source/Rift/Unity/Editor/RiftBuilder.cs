using UnityEditor;
using UnityEngine;
using System.Linq;
public static class RiftBuilder
{
    const string Dir="Assets/Rift/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Rift_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Rift")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Rift.fbx");
        if(!model){Debug.LogError("Place Rift in Assets/Rift");return;}
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Load("BaseColor");
        mat.SetTexture("_BumpMap",Load("Normal"));
        mat.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Load("Emission"));
        mat.SetColor("_EmissionColor",Color.white*3.3f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Rift.mat"));
        var obj=new GameObject("Rift");
        try{
            var mesh=Object.Instantiate(model,obj.transform);
            mesh.name="Model";
            foreach(var r in mesh.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=mat;
            var nodes=mesh.GetComponentsInChildren<Transform>(true);
            Transform Find(string id)=>nodes.Single(n=>n.name==id);
            Vector3 axis=Find("SightFront").position-Find("SightRear").position;
            Vector3 up=Find("SightRear").position-Find("Grip_R").position;
            mesh.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(axis,up))*mesh.transform.rotation;
            mesh.transform.position-=Find("Grip_R").position;
            Find("Muzzle").rotation=Quaternion.identity;
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(obj,AssetDatabase.GenerateUniqueAssetPath(Dir+"Rift.prefab"));
        }finally{Object.DestroyImmediate(obj);}
    }
}
