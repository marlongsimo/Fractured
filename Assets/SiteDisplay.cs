using UnityEngine;
using UnityEngine.Rendering;

// Decorative meshes only. CoreBreak.Near remains authoritative for both teams.
public sealed class SiteDisplay
{
    readonly Material[] lights=new Material[CoreBreak.Sites.Length];

    public SiteDisplay(Transform arena)
    {
        var plate=Resources.Load<GameObject>("Site_Plate/Models/Site_Plate");
        var ring=AtlasMaterial.Create("Site_Plate/Textures/Site_Plate",0);
        ring.DisableKeyword("_EMISSION");
        for(int i=0;i<lights.Length;i++) {
            var site=CoreBreak.Sites[i];
            string id=i==0?"A":"B";
            var root=Object.Instantiate(plate,arena,false).transform;
            root.name="Site "+id;
            root.localPosition=new Vector3(site.X,.001f,site.Y);
            root.localScale*=CoreBreak.Radius/1.65f;
            lights[i]=new Material(ring);
            lights[i].EnableKeyword("_EMISSION");
            lights[i].SetColor("_EmissionColor",Color.white*1.65f);
            var logo=new Material(Shader.Find("Standard"));
            logo.mainTexture=Resources.Load<Texture2D>("Site_Plate/Decals/Site_"+id);
            logo.SetFloat("_Mode",1);
            logo.SetFloat("_Cutoff",.45f);
            logo.SetFloat("_Glossiness",.18f);
            logo.SetOverrideTag("RenderType","TransparentCutout");
            logo.EnableKeyword("_ALPHATEST_ON");
            logo.renderQueue=(int)RenderQueue.AlphaTest;
            foreach(var part in root.GetComponentsInChildren<MeshRenderer>(true)) {
                if(part.name=="DecalPlane") {
                    part.gameObject.SetActive(true);
                    part.enabled=true;
                    part.shadowCastingMode=ShadowCastingMode.Off;
                    part.sharedMaterial=logo;
                    // Present upright lettering to players approaching from south spawn.
                    Align(root,root.position-part.bounds.center,Vector3.forward);
                } else part.sharedMaterial=part.name=="LitSegments"?lights[i]:ring;
            }
        }

        var sign=Resources.Load<GameObject>("Site_Sign/Models/Site_Sign");
        var frame=AtlasMaterial.Create("Site_Sign/Textures/Site_Sign",1.65f);
        var edge=new Material(frame);
        frame.DisableKeyword("_EMISSION");
        var shader=Resources.Load<Shader>("Site_Sign/SiteSign");
        void Mount(string code,Vector3 position,Vector3 normal) {
            var root=Object.Instantiate(sign,arena,false).transform;
            root.name="Sign "+code;
            root.localPosition=position;
            var graphic=new Material(shader);
            graphic.mainTexture=Resources.Load<Texture2D>("Site_Sign/Graphics/"+code);
            foreach(var part in root.GetComponentsInChildren<MeshRenderer>(true)) {
                if(part.name=="Display") {
                    part.sharedMaterial=graphic;
                    Align(root,part.bounds.center-root.position,normal);
                } else part.sharedMaterial=part.name=="EdgeLight"?edge:frame;
            }
        }
        // South cover pair, then the north face of the central container.
        // Left and right refer to the approaching viewer on each side.
        Mount("A_Left",new Vector3(-2,.5f,-5.502f),Vector3.back);
        Mount("B_Right",new Vector3(2,.5f,-5.502f),Vector3.back);
        Mount("A_Right",new Vector3(-1.5f,1.65f,6.502f),Vector3.forward);
        Mount("B_Left",new Vector3(1.5f,1.65f,6.502f),Vector3.forward);
    }

    static void Align(Transform root,Vector3 axis,Vector3 direction)
    {
        var flat=Vector3.ProjectOnPlane(axis,Vector3.up);
        if(flat.sqrMagnitude>.00001f)
            root.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(flat,direction,Vector3.up),Vector3.up)*root.rotation;
    }

    public void Sync(CoreBreak match)
    {
        bool armed=match.State==CoreBreak.Phase.Armed;
        for(int i=0;i<lights.Length;i++) {
            float strength=1.65f;
            if(armed) {
                float period=match.Clock<6?.35f:1;
                strength=i==match.Site?2.3f+Mathf.Cos(2*Mathf.PI*match.Clock/period):.25f;
            }
            lights[i].SetColor("_EmissionColor",Color.white*strength);
        }
    }
}
