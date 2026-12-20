using UnityEngine;

// Only deliberately marked props allow a shot to continue.
public sealed class LightCover : MonoBehaviour
{
    public bool glass;
    public float Factor(WeaponProfile gun)=>glass?gun.glassFactor:gun.crateFactor;
}
