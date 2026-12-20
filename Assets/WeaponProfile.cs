using System;

public enum HitZone { Body, Head, Abdomen, Arm, Leg }

[Serializable]
public class WeaponProfile
{
    public float hip, aimed, motion, airborne, bloom, rise, drift, recovery, aimSeconds;
    public int magazine, reserve, rpm, burstSize;
    public float reloadSeconds, moveScale, burstPause, cycleSeconds, chargeSeconds, chargeFactor;
    public float range, glassFactor, crateFactor, slowStrength, slowSeconds;
    public float head, abdomen, arm, leg;
    public float[] metres, damage, pattern;
    public string weaponClass;
    public string[] modes;
    public WeaponClass Class => (WeaponClass)Enum.Parse(typeof(WeaponClass),weaponClass);
    public float Interval=>60f/rpm;

    public void Validate()
    {
        if(!Enum.IsDefined(typeof(WeaponClass),Class) || magazine<1 || reserve<0 || rpm<=0 ||
           aimSeconds<=0 || reloadSeconds<=0 || moveScale<=0 || range<=0 ||
           metres==null || damage==null || metres.Length!=damage.Length || metres.Length<2 ||
           metres[0]!=0 || metres[metres.Length-1]>range || pattern==null || pattern.Length==0 ||
           modes==null || modes.Length==0 || slowStrength<0 || slowStrength>1 || slowSeconds<=0 ||
           glassFactor<0 || glassFactor>1 || crateFactor<0 || crateFactor>1 ||
           Math.Min(Math.Min(head,abdomen),Math.Min(arm,leg))<=0)
            throw new ArgumentException("Ungültiges Waffenprofil: "+weaponClass);
        for(int i=0;i<metres.Length;i++)
            if(damage[i]<=0 || (i>0 && metres[i]<=metres[i-1]))
                throw new ArgumentException("Ungültige Distanzkurve");
        foreach(string mode in modes)
            if(!(mode=="Auto" || mode=="Semi" || (mode=="Burst" && burstSize>=2 && burstPause>=0)
                || (mode=="Bolt" && cycleSeconds>0) || (mode=="Charge" && chargeSeconds>0 && chargeFactor>=1)))
                throw new ArgumentException("Ungültiger Feuermodus: "+mode);
    }

    public float Cone(float ads,float speed,bool grounded,float burst)
    {
        return hip+(aimed-hip)*ads+speed*motion+(grounded?0:airborne)+burst*bloom;
    }
    public float Horizontal(int index) => drift*pattern[index%pattern.Length];

    public int DamageAt(float distance,HitZone zone,float factor=1)
    {
        if(distance<0 || distance>range) return 0;
        float value=damage[damage.Length-1];
        for(int i=1;i<metres.Length;i++) {
            if(distance>metres[i]) continue;
            float fraction=(distance-metres[i-1])/(metres[i]-metres[i-1]);
            value=damage[i-1]+fraction*(damage[i]-damage[i-1]);
            break;
        }
        float multiplier=zone==HitZone.Head?head:zone==HitZone.Arm?arm:
            zone==HitZone.Leg?leg:zone==HitZone.Abdomen?abdomen:1;
        return (int)Math.Round(value*multiplier*factor,MidpointRounding.AwayFromZero);
    }
}
