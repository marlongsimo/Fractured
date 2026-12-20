using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class NeoHarborSetup
{
    const string Dir = "Assets/Resources/NeoHarbor/";
    static Texture2D Map(string id)
    {
        string path = Dir+"Textures/Harbor_"+id+".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = id=="Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = id=="BaseColor" || id=="Emission";
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Tools/Fractured/Create NeoHarbor")]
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
        mat.enableInstancing=true;
        var folder=AssetDatabase.GenerateUniqueAssetPath("Assets/NeoHarborKit");
        AssetDatabase.CreateFolder("Assets",System.IO.Path.GetFileName(folder));
        AssetDatabase.CreateAsset(mat,folder+"/Harbor.mat");
        var glass=new Material(shader);
        glass.SetColor(rp ? "_BaseColor" : "_Color",new Color(.14f,.84f,.92f,.51f));
        glass.SetFloat(rp ? "_Surface" : "_Mode",rp ? 1f : 2f);
        glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite",0);
        glass.SetOverrideTag("RenderType","Transparent");
        glass.EnableKeyword(rp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
        glass.renderQueue=3000;
        AssetDatabase.CreateAsset(glass,folder+"/Lagoon.mat");
        var prefabs=new System.Collections.Generic.Dictionary<string,GameObject>();
        foreach(var file in System.IO.Directory.GetFiles(Dir+"Models","*.fbx")){
            string key=System.IO.Path.GetFileNameWithoutExtension(file);
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/"+key+".fbx");
            var obj=Object.Instantiate(src);
            try{
                obj.name=key;
                NeoHarbor.Configure(obj,key,mat,glass);
                prefabs[key]=PrefabUtility.SaveAsPrefabAsset(obj,folder+"/"+key+".prefab");
            }finally{Object.DestroyImmediate(obj);}
        }
        var root=new GameObject("Neo Harbor");
        try{
            foreach(var line in System.IO.File.ReadAllLines(Dir+"Layout.csv")){
                if(string.IsNullOrWhiteSpace(line))continue;
                var fields=line.Split(',');
                float Num(int i)=>float.Parse(fields[i],System.Globalization.CultureInfo.InvariantCulture);
                var part=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[fields[0]],root.transform);
                part.transform.localPosition=new Vector3(-Num(1),Num(3),Num(2));
                part.transform.localRotation=Quaternion.AngleAxis(-Num(4),Vector3.up)*part.transform.localRotation;
            }
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(root,folder+"/NeoHarbor_Demo.prefab");
        }finally{Object.DestroyImmediate(root);}
        Debug.Log("Neo Harbor: "+prefabs.Count+" modules in "+folder);
    }
}
