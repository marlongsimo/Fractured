using UnityEngine;

public class RelayDrone : MonoBehaviour
{
    Transform emitter;
    Material surface;
    float flashUntil;
    public bool Ally;
    Material friendly;
    public Vector3 Muzzle => emitter.position + transform.forward*.17f;

    static Texture2D Map(string id) => Resources.Load<Texture2D>("Relay/Relay_"+id);

    public void Setup()
    {
        var model=Instantiate(Resources.Load<GameObject>("Relay/Relay"), transform, false);
        surface=new Material(Shader.Find("Standard"));
        surface.mainTexture=Map("BaseColor");
        surface.SetTexture("_BumpMap",Map("Normal"));
        surface.EnableKeyword("_NORMALMAP");
        surface.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        surface.SetFloat("_GlossMapScale",1f);
        surface.EnableKeyword("_METALLICGLOSSMAP");
        surface.SetTexture("_EmissionMap",Map("Emission"));
        surface.EnableKeyword("_EMISSION");
        if(Ally) {
            friendly=new Material(Shader.Find("Standard"));
            friendly.color=new Color(.02f,.87f,.95f);
            friendly.EnableKeyword("_EMISSION");
            friendly.SetColor("_EmissionColor",new Color(0,.35f,.48f));
        }
        foreach(var mesh in model.GetComponentsInChildren<MeshFilter>(true)) {
            mesh.GetComponent<Renderer>().sharedMaterial=Ally && (mesh.name=="Torso" || mesh.name.StartsWith("Hover")) ? friendly : surface;
            if(mesh.name=="Emitter") {
                emitter=mesh.transform;
                continue;
            }
            var shape=mesh.gameObject.AddComponent<BoxCollider>();
            shape.center=mesh.sharedMesh.bounds.center;
            shape.size=mesh.sharedMesh.bounds.size;
            mesh.gameObject.layer=9;
        }
        // Derive the facing direction from the front-mounted emitter after FBX import.
        var front=Vector3.ProjectOnPlane(emitter.position-transform.position,Vector3.up);
        model.transform.rotation=Quaternion.FromToRotation(front,transform.forward)*model.transform.rotation;
    }

    public void Face(Vector3 target)
    {
        var heading=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
        if(heading.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(heading);
    }

    public void Flash(float until) => flashUntil=until;
    public void Illuminate(float time,bool charging)
    {
        surface.SetColor("_EmissionColor",Color.white*(charging?5f:2.8f));
        surface.color=time<flashUntil?new Color(2f,.45f,.35f):Color.white;
    }

    void OnDestroy() { if(surface) Destroy(surface); if(friendly) Destroy(friendly); }
}
