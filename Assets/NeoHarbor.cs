using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

public static class NeoHarbor
{
    static Texture2D Map(string id) => Resources.Load<Texture2D>("NeoHarbor/Textures/Harbor_"+id);

    public static void Build()
    {
        var rp=GraphicsSettings.currentRenderPipeline;
        var shader=Shader.Find(rp ? "Universal Render Pipeline/Lit" : "Standard");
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
        var glass=new Material(shader);
        glass.SetColor(rp ? "_BaseColor" : "_Color",new Color(.14f,.84f,.92f,.51f));
        glass.SetFloat(rp ? "_Surface" : "_Mode",rp ? 1f : 2f);
        glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite",0);
        glass.SetOverrideTag("RenderType","Transparent");
        glass.EnableKeyword(rp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
        glass.renderQueue=3000;

        var root=new GameObject("Neo Harbor").transform;
        var baseRotation=new Dictionary<string,Quaternion>();
        var templates=new Dictionary<string,GameObject>();
        foreach(var line in Resources.Load<TextAsset>("NeoHarbor/Layout").text.Split('\n')) {
            if(string.IsNullOrWhiteSpace(line)) continue;
            var fields=line.Split(',');
            var key=fields[0];
            float Num(int i)=>float.Parse(fields[i],System.Globalization.CultureInfo.InvariantCulture);
            GameObject obj;
            if(!templates.TryGetValue(key,out var template)) {
                obj=Object.Instantiate(Resources.Load<GameObject>("NeoHarbor/Models/"+key),root,false);
                Configure(obj,key,mat,glass);
                templates[key]=obj;
                baseRotation[key]=obj.transform.localRotation;
            } else {
                obj=Object.Instantiate(template,root,false);
            }
            obj.transform.localPosition=new Vector3(-Num(1),Num(3),Num(2));
            obj.transform.localRotation=Quaternion.AngleAxis(-Num(4),Vector3.up)*baseRotation[key];
        }
        foreach(int sign in new[]{-1,1}) {
            Edge(root,new Vector3(sign*20.25f,4,0),new Vector3(.5f,12,33));
            Edge(root,new Vector3(0,4,sign*16.25f),new Vector3(41,12,.5f));
        }
    }

    static void Edge(Transform root,Vector3 position,Vector3 size)
    {
        var edge=new GameObject("Quay boundary");
        edge.transform.SetParent(root,false);
        edge.transform.localPosition=position;
        edge.AddComponent<BoxCollider>().size=size;
    }

    public static void Configure(GameObject obj,string key,Material mat,Material glass)
    {
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true)){
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=(slots[i] && slots[i].name.Contains("Lagoon")) || i==1 ? glass : mat;
            r.sharedMaterials=slots;
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            if(key=="Rail_2" || key=="Crate_1") r.gameObject.AddComponent<LightCover>().glass=key=="Rail_2";
            if(key=="Sea" || key.StartsWith("Skyline") || key=="Freighter") continue;
            if(key=="Door_2" || key.StartsWith("Stair") || key=="Gantry" || key=="Light_1"){
                r.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            }else{
                var box=r.gameObject.AddComponent<BoxCollider>();
                box.center=mesh.bounds.center;box.size=mesh.bounds.size;
            }
        }
    }
}
