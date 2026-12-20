using UnityEngine;

public static class ShieldMount
{
    static Material material;
    static Texture2D Map(string id)=>Resources.Load<Texture2D>("Shield/Textures/Shield_Emitter_"+id);

    public static ShieldCells Attach(Transform parent,Vector3 position,Vector3 outward,int layer)
    {
        if(!material) {
            material=new Material(Shader.Find("Standard"));
            material.mainTexture=Map("BaseColor");
            material.SetTexture("_BumpMap",Map("Normal"));
            material.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
            material.SetFloat("_GlossMapScale",1);
            material.SetTexture("_EmissionMap",Map("Emission"));
            material.SetColor("_EmissionColor",Color.white*3.3f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.EnableKeyword("_EMISSION");
        }
        var obj=Object.Instantiate(Resources.Load<GameObject>("Shield/Models/Shield_Emitter"));
        obj.transform.position=position;
        Renderer left=null,right=null;
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>()) {
            r.sharedMaterial=material;
            r.gameObject.layer=layer;
            if(r.name=="Lens_L") left=r;
            if(r.name=="Lens_R") right=r;
        }
        var front=(left.transform.position+right.transform.position)*.5f-position;
        obj.transform.rotation=Quaternion.FromToRotation(front,outward)*obj.transform.rotation;
        obj.transform.SetParent(parent,true);
        var cells=obj.AddComponent<ShieldCells>();
        cells.Bind(left,right);
        return cells;
    }
}
