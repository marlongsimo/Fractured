using UnityEditor;
using UnityEngine;
using System.Linq;
public static class ShieldBuilder
{
    const string Dir="Assets/Resources/Shield/";
    static Texture2D Load(string id)
    {
        var path=Dir+"Textures/Shield_Emitter_"+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=id=="BaseColor" || id=="Emission";
        imp.maxTextureSize=1024;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    [MenuItem("Tools/Fractured/Create Shield")]
    static void Build()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Shield_Emitter.fbx");
        if(!model){Debug.LogError("Place Shield in Assets/Shield");return;}
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Load("BaseColor");
        mat.SetTexture("_BumpMap",Load("Normal"));
        mat.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Load("Emission"));
        Load("CellMask");
        mat.SetColor("_EmissionColor",Color.white*3.3f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath("Assets/Shield.mat"));
        var obj=Object.Instantiate(model);
        try{
            obj.name="Shield_Emitter";
            var renderers=obj.GetComponentsInChildren<MeshRenderer>(true);
            foreach(var r in renderers) r.sharedMaterial=mat;
            obj.AddComponent<ShieldCells>().Bind(renderers.Single(r=>r.name=="Lens_L"),renderers.Single(r=>r.name=="Lens_R"));
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(obj,AssetDatabase.GenerateUniqueAssetPath("Assets/Shield_Emitter.prefab"));
        }finally{Object.DestroyImmediate(obj);}
    }
}
