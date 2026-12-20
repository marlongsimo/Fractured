using UnityEditor;
using UnityEngine;
using System.Linq;
public static class LyraDroneBuilder
{
    const string Dir="Assets/LyraDrone/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Lyra_Drone_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=1024;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Lyra Drone")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Lyra_Drone.fbx");
        if(!model){Debug.LogError("Place LyraDrone in Assets/LyraDrone");return;}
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
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Lyra_Drone.mat"));

        foreach(string name in new[]{"Lyra_Drone","Lyra_Drone_Folded"}){
            var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/"+name+".fbx"));
            try{
                obj.name=name;
                foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=mat;
                var lens=obj.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Lens");
                obj.transform.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(lens.position-obj.transform.position,Vector3.up).normalized,Vector3.forward)*obj.transform.rotation;
                PrefabUtility.SaveAsPrefabAsset(obj,AssetDatabase.GenerateUniqueAssetPath(Dir+name+".prefab"));
            }finally{Object.DestroyImmediate(obj);}
        }
    }
}
