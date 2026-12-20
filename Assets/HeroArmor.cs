using UnityEngine;
using System.Collections.Generic;

public static class HeroArmor
{
    public static readonly Color Enemy=new Color(1f,.36f,.025f);
    static readonly int Status=Shader.PropertyToID("_Status");
    public static string Path(HeroId hero)=>hero==HeroId.Vex?"Vex/Vex_LOD0":$"{hero}Rig/Models/{hero}";

    // Copy only the level's renderers. All three meshes use one animated rig and one hitbox set.
    public static Material Bind(HeroId hero,GameObject model,bool ally)
    {
        string prefix=hero==HeroId.Vex?"Vex/Vex":$"{hero}Rig/Textures/{hero}";
        var mat=new Material(Resources.Load<Shader>("TeamArmor"));
        foreach(var map in new[]{"BaseColor","Normal","MetalSmooth","Emission","TeamMask"}) {
            string key=map=="BaseColor"?"_MainTex":map=="Normal"?"_BumpMap":
                map=="MetalSmooth"?"_MetallicGlossMap":map=="Emission"?"_EmissionMap":"_TeamMask";
            mat.SetTexture(key,Resources.Load<Texture2D>(prefix+"_"+map));
        }
        mat.SetColor("_TeamColor",ally?new Color(.045f,.91f,.76f):Enemy);
        mat.SetFloat("_SecondUV",hero==HeroId.Vex?1:0);
        var bones=new Dictionary<string,Transform>();
        foreach(var t in model.GetComponentsInChildren<Transform>(true)) bones[t.name]=t;
        var levels=new LOD[3];
        var full=model.GetComponentsInChildren<Renderer>(true);
        void Dress(Renderer r) {
            r.sharedMaterial=mat;
            if(!r.name.StartsWith("Hair")) return;
            var hair=new MaterialPropertyBlock();
            hair.SetFloat("_Hair",1);
            r.SetPropertyBlock(hair);
        }
        foreach(var r in full) Dress(r);
        levels[0]=new LOD(.44f,full);
        for(int i=1;i<=2;i++) {
            var path=hero==HeroId.Vex?"Vex/Vex_LOD"+i:Path(hero)+"_LOD"+i;
            var src=Resources.Load<GameObject>(path);
            var renderers=new List<Renderer>();
            Transform Map(Transform t)=>!t || t==src.transform?model.transform:bones[t.name];
            foreach(var mesh in src.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                var copy=new GameObject(mesh.name+" LOD"+i){layer=model.layer};
                var tr=copy.transform;
                tr.SetParent(Map(mesh.transform.parent),false);
                tr.localPosition=mesh.transform.localPosition;
                tr.localRotation=mesh.transform.localRotation;
                tr.localScale=mesh.transform.localScale;
                var skin=copy.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh=mesh.sharedMesh;
                skin.bones=System.Array.ConvertAll(mesh.bones,Map);
                skin.rootBone=Map(mesh.rootBone);
                skin.localBounds=mesh.localBounds;
                Dress(skin);
                renderers.Add(skin);
            }
            levels[i]=new LOD(i==1?.19f:0,renderers.ToArray());
        }
        var group=model.AddComponent<LODGroup>();
        group.SetLODs(levels);
        group.RecalculateBounds();
        return mat;
    }

    public static void Tint(Material suit,bool dead,bool hit,bool reveal)
    {
        suit.SetVector(Status,new Vector4(dead?1:0,hit?1:0,reveal?1:0,0));
    }
}
