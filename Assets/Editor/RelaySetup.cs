using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class RelaySetup
{
    const string Dir = "Assets/Resources/Relay/";
    static Texture2D Map(string id)
    {
        string path = Dir+"Relay_"+id+".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = id=="Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = id=="BaseColor" || id=="Emission";
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Tools/Fractured/Create Relay")]
    static void Build()
    {
        var rp=GraphicsSettings.currentRenderPipeline;
        var shader=Shader.Find(rp ? "Universal Render Pipeline/Lit" : "Standard");
        if(!shader || (rp && !rp.GetType().Name.Contains("Universal"))) {
            Debug.LogError("URP or Built-in required."); return;
        }
        var mat=new Material(shader);
        mat.SetTexture(rp ? "_BaseMap" : "_MainTex",Map("BaseColor"));
        mat.SetTexture("_BumpMap",Map("Normal"));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        mat.EnableKeyword(rp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
        mat.SetFloat(rp ? "_Smoothness" : "_GlossMapScale",1f);
        mat.EnableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap",Map("Emission"));
        mat.SetColor("_EmissionColor",Color.white*2.8f);
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath("Assets/Relay.mat"));
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Relay.fbx");
        var go=Object.Instantiate(model);
        go.name="Relay";
        try {
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)) {
                r.sharedMaterial=mat;
                if (r.name=="Emitter") continue;
                var box=r.gameObject.AddComponent<BoxCollider>();
                var bounds=r.GetComponent<MeshFilter>().sharedMesh.bounds;
                box.center=bounds.center;
                box.size=bounds.size;
            }
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(go,AssetDatabase.GenerateUniqueAssetPath("Assets/Relay.prefab"));
        } finally { Object.DestroyImmediate(go); }
    }
}
