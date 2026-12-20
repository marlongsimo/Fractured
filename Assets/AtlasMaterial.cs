using UnityEngine;

public static class AtlasMaterial
{
    public static Material Create(string prefix,float glow)
    {
        Texture2D Map(string id)=>Resources.Load<Texture2D>(prefix+"_"+id);
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Map("BaseColor");
        mat.SetTexture("_BumpMap",Map("Normal"));
        mat.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Map("Emission"));
        mat.SetColor("_EmissionColor",Color.white*glow);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        return mat;
    }
}
