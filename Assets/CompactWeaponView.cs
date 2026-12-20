using UnityEngine;
using System.Linq;

// Coordinates in metres relative to the weapon rig, after FBX axis conversion.
public sealed class CompactWeaponView
{
    readonly Transform model,slide,trigger,magazine;
    readonly Vector3 slideHome,magHome,magAxis;
    readonly Quaternion triggerHome;
    public readonly Vector3 sight,muzzle,support,socket;
    readonly bool smg;
    public readonly MagazineSwap swap;

    public CompactWeaponView(Transform rig,Transform eye,bool smg)
    {
        this.smg=smg;
        string id=smg?"Rift":"Spark";
        model=Object.Instantiate(Resources.Load<GameObject>(id+"/Models/"+id),rig,false).transform;
        var nodes=model.GetComponentsInChildren<Transform>(true);
        foreach(var part in nodes) part.gameObject.layer=30;
        Transform Node(string key)=>nodes.Single(n=>n.name==key);
        Vector3 Local(string key)=>rig.InverseTransformPoint(Node(key).position);
        Vector3 forward=Local("SightFront")-Local("SightRear");
        Vector3 up=Local("SightRear")-Local("Grip_R");
        model.localRotation=Quaternion.Inverse(Quaternion.LookRotation(forward,up))*model.localRotation;
        model.localPosition-=Local("Grip_R");
        sight=Local("SightRear");
        muzzle=Local("Muzzle");
        support=Local("Grip_L");
        socket=Local("MagSocket");
        magAxis=smg?Vector3.down:-socket.normalized;
        slide=Node(smg?"Bolt":"Slide");
        slideHome=slide.localPosition;
        trigger=Node("Trigger");
        triggerHome=trigger.localRotation;
        magazine=Node("Magazine");
        magHome=magazine.localPosition;

        var mat=AtlasMaterial.Create(id+"/Textures/"+id,3.3f);
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()) {
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        swap=new MagazineSwap(magazine,eye,smg?2.45f:2.2f);
    }

    public void Show(bool value)=>model.gameObject.SetActive(value);

    public Vector3 Animate(Transform rig,float kick,float drop,Vector3? tracked=null)
    {
        slide.localPosition=slideHome;
        slide.position-=rig.forward*(.027f*kick);
        trigger.localRotation=triggerHome;
        trigger.Rotate(rig.right,10*kick,Space.World);
        var displacement=tracked??magAxis*((smg?.17f:.11f)*drop);
        magazine.localPosition=magHome;
        magazine.position+=rig.rotation*displacement;
        return displacement;
    }
}
