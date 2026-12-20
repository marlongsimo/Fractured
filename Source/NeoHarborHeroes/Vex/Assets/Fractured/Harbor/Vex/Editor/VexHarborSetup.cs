using UnityEngine;
using UnityEditor;
using System.Linq;
using System;

public static class VexHarborSetup
{
    const string Dir="Assets/Fractured/Harbor/Vex/";
    [MenuItem("Tools/Fractured/Harbor/Build Vex LOD")]
    static void Build()
    {
        string Model(int i)=>Dir+"Vex_LOD"+i+".fbx";
        for(int i=0;i<3;i++){
            var imp=(ModelImporter)AssetImporter.GetAtPath(Model(i));
            imp.generateSecondaryUV=false;
            imp.importAnimation=false;
            imp.optimizeGameObjects=false;
            imp.animationType=ModelImporterAnimationType.Human;
            imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            imp.SaveAndReimport();
        }
        var ti=(TextureImporter)AssetImporter.GetAtPath(Dir+"Vex_TeamMask.png");
        ti.sRGBTexture=false;ti.maxTextureSize=2048;ti.wrapMode=TextureWrapMode.Clamp;
        ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();
        var mat=new Material(Shader.Find("Fractured/Vex Team BuiltIn"));
        var props=new[]{"_MainTex","_BumpMap","_MetallicGlossMap","_EmissionMap","_TeamMask"};
        int j=0;
        foreach(var k in new[]{"BaseColor","Normal","MetalSmooth","Emission","TeamMask"}){
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>((k=="TeamMask"?Dir:"Assets/Resources/Vex/")+"Vex_"+k+".png");
            if(!tex) throw new Exception("Missing original Vex texture "+k);
            mat.SetTexture(props[j++],tex);
        }
        AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"VexTeam.mat"));
        GameObject Spawn(int i)=>UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model(i)));
        var root=Spawn(0);
        try{
            root.name="Vex_Harbor";
            var map=root.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            var levels=new LOD[3];
            for(int i=0;i<3;i++){
                var src=i==0?root:Spawn(i);
                try{
                    var r=src.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if(r.sharedMesh.uv2.Length==0) throw new Exception("Missing TeamUV");
                    r.sharedMaterial=mat;
                    if(i>0){
                        r.bones=r.bones.Select(t=>map[t.name]).ToArray();
                        if(r.rootBone) r.rootBone=map[r.rootBone.name];
                        var parent=r.transform.parent;
                        r.transform.SetParent(parent==src.transform?root.transform:map[parent.name],false);
                    }
                    levels[i]=new LOD(new[]{.44f,.19f,.008f}[i],new Renderer[]{r});
                } finally{ if(i>0) UnityEngine.Object.DestroyImmediate(src); }
            }
            var group=root.AddComponent<LODGroup>();group.SetLODs(levels);group.RecalculateBounds();
            var animator=root.GetComponent<Animator>();
            if(animator) animator.applyRootMotion=false;
            Selection.activeObject=PrefabUtility.SaveAsPrefabAsset(root,AssetDatabase.GenerateUniqueAssetPath(Dir+"Vex_Harbor.prefab"));
        }finally{UnityEngine.Object.DestroyImmediate(root);}
        AssetDatabase.SaveAssets();
    }
}
