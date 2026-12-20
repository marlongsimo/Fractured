using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Linq;

public static class SitePlateBuilder
{
    const string Dir="Assets/Site_Plate/";
    static Texture2D Load(string id, bool decal=false)
    {
        string path=Dir+(decal ? "Decals/Site_" : "Textures/Site_Plate_")+id+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=id=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.sRGBTexture=decal || id=="BaseColor" || id=="Emission";
        imp.alphaIsTransparency=decal;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.maxTextureSize=1024;
        imp.anisoLevel=8;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Tools/Fractured/Create Site Plates")]
    static void Build()
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Site_Plate.fbx");
        if(!src){Debug.LogError("Expected Assets/Site_Plate/Models/Site_Plate.fbx");return;}
        var folder=AssetDatabase.GenerateUniqueAssetPath(Dir+"Kit");
        AssetDatabase.CreateFolder(Dir.TrimEnd('/'),System.IO.Path.GetFileName(folder));
        var shader=Shader.Find("Standard");
        var body=new Material(shader);
        body.mainTexture=Load("BaseColor");
        body.SetTexture("_BumpMap",Load("Normal"));
        body.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
        body.SetFloat("_GlossMapScale",1f);
        body.EnableKeyword("_NORMALMAP");
        body.EnableKeyword("_METALLICGLOSSMAP");
        var lit=new Material(body);
        lit.SetTexture("_EmissionMap",Load("Emission"));
        lit.SetColor("_EmissionColor",Color.white*1.65f);
        lit.EnableKeyword("_EMISSION");
        lit.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(body,folder+"/RingBase.mat");
        AssetDatabase.CreateAsset(lit,folder+"/Amber.mat");
        foreach(string code in new[]{"A","B","Blank"})
        {
            var obj=new GameObject("Site_"+code);
            try {
                var model=Object.Instantiate(src,obj.transform);
                model.name="Site_Plate";
                var renderers=model.GetComponentsInChildren<MeshRenderer>(true);
                MeshRenderer Part(string id)=>renderers.Single(r=>r.name==id);
                Part("RingBase").sharedMaterial=body;
                Part("LitSegments").sharedMaterial=lit;
                var plane=Part("DecalPlane");
                var towardCenter=obj.transform.position-plane.bounds.center;
                model.transform.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(towardCenter,Vector3.up).normalized,Vector3.forward)*model.transform.rotation;
                plane.shadowCastingMode=ShadowCastingMode.Off;
                if(code=="Blank") plane.enabled=false;
                else {
                    var logo=new Material(shader);
                    logo.mainTexture=Load(code,true);
                    logo.SetFloat("_Mode",1f);
                    logo.SetFloat("_Cutoff",0.45f);
                    logo.SetFloat("_Glossiness",0.18f);
                    logo.SetOverrideTag("RenderType","TransparentCutout");
                    logo.EnableKeyword("_ALPHATEST_ON");
                    logo.renderQueue=(int)RenderQueue.AlphaTest;
                    AssetDatabase.CreateAsset(logo,folder+"/Decal_"+code+".mat");
                    plane.sharedMaterial=logo;
                    plane.enabled=true;
                }
                obj.AddComponent<SiteRadius>();
                PrefabUtility.SaveAsPrefabAsset(obj,folder+"/"+obj.name+".prefab");
            }finally{Object.DestroyImmediate(obj);}
        }
    }
}
