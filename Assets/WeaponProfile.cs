using UnityEngine;

[System.Serializable]
public class WeaponProfile
{
    public float hip, aimed, motion, airborne, bloom, rise, drift, recovery, aimSeconds, interval;
    public int magazine;
    public string weaponClass;
    public WeaponClass Class => (WeaponClass)System.Enum.Parse(typeof(WeaponClass),weaponClass,true);
    public float Cone(float ads,float speed,bool grounded,float burst)
    {
        return Mathf.Lerp(hip,aimed,ads)+speed*motion+(grounded?0:airborne)+burst*bloom;
    }
    public Vector2 Kick(float ads,float burst)
    {
        float gain=Mathf.Lerp(1,.68f,ads)*(1+.065f*burst);
        return new Vector2(Random.Range(-drift,drift),rise)*gain;
    }
}
