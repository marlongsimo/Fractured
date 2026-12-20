using UnityEngine;
using UnityEngine.Rendering;

// The simulation supplies world poses and a paused clock. The view owns no gameplay state.
public sealed class LyraDroneView
{
    readonly Transform root, origin;
    readonly LineRenderer beam;
    readonly Wing left,right;
    static Material shell, mint;
    float fold, previous;
    bool initialized;

    // Derive axes from the deployed FBX so mirrored pivots and importer rotations are preserved.
    sealed class Wing
    {
        readonly Transform wing, rotor;
        readonly Quaternion wingRest, rotorRest;
        readonly Vector3 hingeAxis, rotorAxis;

        public Wing(Transform rotor, Transform root)
        {
            this.rotor=rotor;
            wing=rotor.parent;
            wingRest=wing.localRotation;
            rotorRest=rotor.localRotation;
            Vector3 outward=(rotor.position-wing.position).normalized;
            hingeAxis=wing.InverseTransformDirection(Vector3.Cross(outward,root.up).normalized);
            rotorAxis=rotor.InverseTransformDirection(root.up);
        }

        public void Set(float angle,float spin)
        {
            wing.localRotation=wingRest*Quaternion.AngleAxis(angle,hingeAxis);
            rotor.localRotation=rotorRest*Quaternion.AngleAxis(spin,rotorAxis);
        }
    }

    public LyraDroneView(Transform parent,int layer)
    {
        root=new GameObject("Lyra Drone").transform;
        root.SetParent(parent,false);
        root.gameObject.layer=layer;
        var model=Object.Instantiate(Resources.Load<GameObject>("LyraDrone/Models/Lyra_Drone"),root,false).transform;
        var parts=model.GetComponentsInChildren<Transform>(true);
        Transform Part(string name)=>System.Array.Find(parts,t=>t.name==name);
        foreach(var part in parts) part.gameObject.layer=layer;
        var front=Vector3.ProjectOnPlane(Part("Lens").position-model.position,root.up);
        model.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(front,root.forward,root.up),root.up)*model.rotation;
        origin=Part("BeamOrigin");
        left=new Wing(Part("Rotor_L"),root);
        right=new Wing(Part("Rotor_R"),root);
        if(!shell) shell=AtlasMaterial.Create("LyraDrone/Textures/Lyra_Drone",1.55f);
        foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>(true)) {
            mesh.sharedMaterial=shell;
            mesh.shadowCastingMode=ShadowCastingMode.Off;
        }
        if(!mint) mint=new Material(Shader.Find("Unlit/Color")){color=new Color(.27f,1f,.77f)};
        beam=root.gameObject.AddComponent<LineRenderer>();
        beam.enabled=false;
        beam.useWorldSpace=true;
        beam.positionCount=2;
        beam.numCapVertices=4;
        beam.shadowCastingMode=ShadowCastingMode.Off;
        beam.receiveShadows=false;
        beam.sharedMaterial=mint;
    }

    public void Show(bool visible)
    {
        if(!visible) {
            beam.enabled=false;
            initialized=false;
        }
        root.gameObject.SetActive(visible);
    }

    public void Pose(Vector3 position,Quaternion rotation,float time,bool folded,Vector3? beamEnd)
    {
        root.SetPositionAndRotation(position,rotation);
        float target=folded?1:0;
        fold=initialized && time>=previous ? Mathf.MoveTowards(fold,target,(time-previous)*2) : target;
        previous=time;
        initialized=true;
        float angle=Mathf.SmoothStep(0,76,fold);
        float spin=360f*Mathf.Repeat(time*6.5f,1);
        left.Set(angle,spin);
        right.Set(angle,-spin);
        beam.enabled=beamEnd.HasValue && !folded;
        if(!beam.enabled) return;
        beam.SetPosition(0,origin.position);
        beam.SetPosition(1,beamEnd.Value);
        beam.startWidth=.014f;
        beam.endWidth=.035f+.006f*Mathf.Sin(12*time);
    }
}
