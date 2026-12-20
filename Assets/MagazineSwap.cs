using UnityEngine;

// One spare mesh per weapon, with no physics or hit colliders. Both the free
// flight and the belt reach live in weapon-camera space on the viewmodel layer.
public sealed class MagazineSwap
{
    readonly Transform seated,spent,eye;
    readonly Vector3 centre;
    readonly float speed;
    readonly Quaternion home;
    Vector3 launch;
    Quaternion initial;
    float previous=-1;

    public MagazineSwap(Transform magazine,Transform camera,float throwSpeed)
    {
        seated=magazine;
        eye=camera;
        speed=throwSpeed;
        home=seated.localRotation;
        centre=seated.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        // Keep the original FBX hierarchy and scale, even while tumbling.
        spent=Object.Instantiate(seated,seated.parent,false);
        spent.name="Discarded magazine";
        spent.gameObject.SetActive(false);
    }

    public void Reset()
    {
        if(previous<0) return;
        previous=-1;
        seated.localRotation=home;
        if(!seated.gameObject.activeSelf) seated.gameObject.SetActive(true);
        if(spent.gameObject.activeSelf) spent.gameObject.SetActive(false);
    }

    public void Animate(float phase,float seconds,VexArms arms,VexView fallback)
    {
        if(phase<=.27f || phase>=.8f) { Reset();return; }
        float flick=ReloadMotion.Flick(phase);
        float belt=ReloadMotion.Belt(phase);
        var wrist=arms!=null?arms.SupportWrist:fallback.SupportWrist;
        Vector3 start=wrist.position;
        // Draw the magazine clear before the wrist snaps out to the left.
        Vector3 goal=eye.InverseTransformPoint(start)+new Vector3(-.155f,.068f,.026f)*flick;
        goal=Vector3.Lerp(goal,new Vector3(-.218f,-.58f,.13f),belt);
        // Lift the replacement beside the gun before aligning it with the well.
        float present=ReloadMotion.Present(phase);
        goal+=new Vector3(-.085f,.018f,.012f)*present;
        var turn=Quaternion.AngleAxis(24*flick-12*belt-14*present,eye.forward);
        if(arms!=null) arms.ReachMagazine(eye.TransformPoint(goal),turn,ReloadMotion.Open(phase),
            eye.TransformDirection(new Vector3(-.6f,-1,-.35f)),Mathf.Clamp01(4*belt));
        else wrist.position=eye.TransformPoint(goal);
        seated.position=wrist.position+turn*(seated.position-start);
        seated.rotation=turn*(seated.parent.rotation*home);
        bool show=ReloadMotion.InHandOrGun(phase);
        if(seated.gameObject.activeSelf!=show) seated.gameObject.SetActive(show);

        float t=ReloadMotion.Flight(phase,seconds);
        float last=previous;
        previous=phase;
        if(t<0) {
            launch=eye.InverseTransformPoint(seated.TransformPoint(centre));
            initial=Quaternion.Inverse(eye.rotation)*seated.rotation;
        }
        if(t<0 || t>.32f) {
            if(spent.gameObject.activeSelf) spent.gameObject.SetActive(false);
            return;
        }
        if(!spent.gameObject.activeSelf) {
            // Interpolate across the release frame, then stop tracking the wrist.
            float f=last<0?1:Mathf.InverseLerp(last,phase,ReloadMotion.Release);
            launch=Vector3.Lerp(launch,eye.InverseTransformPoint(seated.TransformPoint(centre)),f);
            initial=Quaternion.Slerp(initial,Quaternion.Inverse(eye.rotation)*seated.rotation,f);
            spent.gameObject.SetActive(true);
        }
        Vector3 pos=launch+new Vector3(-speed,.64f,.52f)*t+Vector3.down*(4.905f*t*t);
        spent.rotation=eye.rotation*Quaternion.AngleAxis(740*t,new Vector3(.35f,-.25f,1))*initial;
        spent.position=eye.TransformPoint(pos)-spent.TransformVector(centre);
    }
}
