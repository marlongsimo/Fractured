using UnityEngine;
public sealed class PulseSensor:MonoBehaviour
{
    public Transform[] feet;
    public Transform head;
    [Range(0,1)] public float folded;
    public float yawDegrees;
    private readonly Quaternion[] open = new Quaternion[3];
    private readonly Vector3[] hinges = new Vector3[3];
    Quaternion initial;
    void Awake(){
        initial=head.localRotation;
        for(int i=0;i<3;i++){
            var f=feet[i];
            open[i]=f.localRotation;
            var direction=Vector3.ProjectOnPlane(f.position-transform.position,transform.up);
            hinges[i]=f.parent.InverseTransformDirection(Vector3.Cross(direction,transform.up).normalized);
        }
    }
    void LateUpdate(){
        for(int i=0;i<3;i++)
            feet[i].localRotation=Quaternion.AngleAxis(99f*Mathf.Clamp01(folded),hinges[i])*open[i];
        head.localRotation=Quaternion.AngleAxis(yawDegrees,head.parent.InverseTransformDirection(transform.up))*initial;
    }
}
