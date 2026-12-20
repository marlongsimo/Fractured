using System;

public enum WeaponClass { Pistol, SMG, Rifle, Shotgun, Sniper }

public sealed class HitSlow
{
    // One timer per class. Refreshes cannot stack, even for multiple pellets.
    static readonly (float strength, float seconds)[] tuning = {
        (.12f, .20f), // Pistol
        (.18f, .25f), // SMG
        (.28f, .35f), // Rifle
        (.36f, .40f), // Shotgun
        (.45f, .50f)  // Sniper
    };
    readonly float[] ends = new float[tuning.Length];

    public void Clear() => Array.Clear(ends,0,ends.Length);

    public void Apply(WeaponClass source,float now)
    {
        int i=(int)source;
        ends[i]=now+tuning[i].seconds;
    }

    public float Reduction(float now)
    {
        float strongest=0;
        for(int i=0;i<ends.Length;i++) {
            float left=ends[i]-now;
            if(left<=0) continue;
            // Full effect for half the duration, then a linear recovery.
            float scale=Math.Min(1f,2f*left/tuning[i].seconds);
            strongest=Math.Max(strongest,tuning[i].strength*scale);
        }
        return strongest;
    }
}
