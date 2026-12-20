using UnityEngine;
using System.Linq;

// Coordinates in metres relative to the weapon rig, after FBX axis conversion.
public sealed class SparkView
{
    readonly Transform model,slide,trigger,magazine;
    readonly Vector3 slideHome,magHome,magAxis;
    readonly Quaternion triggerHome;
    public readonly Vector3 sight,muzzle;

    public SparkView(Transform rig)
    {
        model=Object.Instantiate(Resources.Load<GameObject>("Spark/Models/Spark"),rig,false).transform;
        var nodes=model.GetComponentsInChildren<Transform>(true);
        foreach(var part in nodes) part.gameObject.layer=30;
        Transform Node(string id)=>nodes.Single(n=>n.name==id);
        Vector3 Local(string id)=>rig.InverseTransformPoint(Node(id).position);
        Vector3 forward=Local("SightFront")-Local("SightRear");
        Vector3 up=Local("SightRear")-Local("Grip_R");
        model.localRotation=Quaternion.Inverse(Quaternion.LookRotation(forward,up))*model.localRotation;
        model.localPosition-=Local("Grip_R");
        sight=Local("SightRear");
        muzzle=Local("Muzzle");
        magAxis=(Local("Grip_R")-Local("MagSocket")).normalized;
        slide=Node("Slide");
        slideHome=slide.localPosition;
        trigger=Node("Trigger");
        triggerHome=trigger.localRotation;
        magazine=Node("Magazine");
        magHome=magazine.localPosition;

        Texture2D Map(string id)=>Resources.Load<Texture2D>("Spark/Textures/Spark_"+id);
        var mat=new Material(Shader.Find("Standard"));
        mat.mainTexture=Map("BaseColor");
        mat.SetTexture("_BumpMap",Map("Normal"));
        mat.SetTexture("_MetallicGlossMap",Map("MetalSmooth"));
        mat.SetFloat("_GlossMapScale",1f);
        mat.SetTexture("_EmissionMap",Map("Emission"));
        mat.SetColor("_EmissionColor",Color.white*3.3f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.EnableKeyword("_EMISSION");
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()) {
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public void Show(bool value)=>model.gameObject.SetActive(value);

    public Vector3 Animate(Transform rig,float kick,float drop)
    {
        slide.localPosition=slideHome;
        slide.position-=rig.forward*(.027f*kick);
        trigger.localRotation=triggerHome;
        trigger.Rotate(rig.right,10*kick,Space.World);
        var displacement=magAxis*(.11f*drop);
        magazine.localPosition=magHome;
        magazine.position+=rig.rotation*displacement;
        return displacement;
    }
}
