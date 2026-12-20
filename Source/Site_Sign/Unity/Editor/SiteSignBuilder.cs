using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.Linq;

public static class SiteSignBuilder
{
    const string Dir="Assets/Site_Sign/";
    static Texture2D Load(string id, bool decal=false)
    {
        string path=Dir+(decal ? "Graphics/" : "Textures/Site_Sign_")+id+".png";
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

    [MenuItem("Tools/Fractured/Create Site Signs")]
    static void Build()
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/Site_Sign.fbx");
        if(!src){Debug.LogError("Expected Assets/Site_Sign/Models/Site_Sign.fbx");return;}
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
        AssetDatabase.CreateAsset(body,folder+"/Frame.mat");
        AssetDatabase.CreateAsset(lit,folder+"/Amber.mat");
        var displayShader=Shader.Find("Fractured/Site Sign");
        if(!displayShader) throw new System.InvalidOperationException("Site Sign shader missing");
        foreach(string code in new[]{"Blank","A_Left","A_Straight","A_Right","B_Left","B_Straight","B_Right"})
        {
            var obj=new GameObject("Sign_"+code);
            try {
                var model=Object.Instantiate(src,obj.transform);
                model.name="Site_Sign";
                var renderers=model.GetComponentsInChildren<MeshRenderer>(true);
                var screen=renderers.Single(r=>r.name=="Display");
                var label=new Material(displayShader);
                if(code!="Blank")label.mainTexture=Load(code,true);
                else label.SetFloat("_Show",0f);
                AssetDatabase.CreateAsset(label,folder+"/"+code+".mat");
                foreach(var r in renderers)
                    r.sharedMaterial=r==screen ? label : r.name=="EdgeLight" ? lit : body;
                var forward=Vector3.ProjectOnPlane(screen.bounds.center-obj.transform.position,Vector3.up);
                if(forward.sqrMagnitude>0.00001f)
                    model.transform.rotation=Quaternion.FromToRotation(forward.normalized,Vector3.forward)*model.transform.rotation;
                PrefabUtility.SaveAsPrefabAsset(obj,folder+"/"+obj.name+".prefab");
            }finally{Object.DestroyImmediate(obj);}
        }
    }
}
