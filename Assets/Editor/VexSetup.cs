using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class VexSetup
{
    const string Dir = "Assets/Resources/Vex/";
    static Texture2D Map(string id)
    {
        string path = Dir+"Vex_"+id+".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = id=="Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = id=="BaseColor" || id=="Emission";
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Tools/Fractured/Create Vex")]
    static void Build()
    {
        var rp=GraphicsSettings.currentRenderPipeline;
        var shader=Shader.Find(rp ? "Universal Render Pipeline/Lit" : "Standard");
        if(!shader || (rp && !rp.GetType().Name.Contains("Universal"))) {
            Debug.LogError("URP or Built-in required."); return;
        }
        var importer=(ModelImporter)AssetImporter.GetAtPath(Dir+"Vex.fbx");
        importer.animationType=ModelImporterAnimationType.Human;
        importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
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
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath("Assets/Vex.mat"));
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Vex.fbx");
        var go=Object.Instantiate(model);
        go.name="Vex";
        var anim=go.GetComponent<Animator>();
        if(!anim || !anim.avatar || !anim.avatar.isValid || !anim.avatar.isHuman) Debug.LogWarning("Check Vex > Rig > Configure. Verify mapping and enforce T-pose.");
        try {
            foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                r.sharedMaterial=mat;
            }
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(go,AssetDatabase.GenerateUniqueAssetPath("Assets/Vex.prefab"));
        } finally { Object.DestroyImmediate(go); }
    }
}
