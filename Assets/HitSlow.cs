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

    readonly float[] protectedEnds=new float[tuning.Length];
    public void Clear() {
        Array.Clear(ends,0,ends.Length);
        Array.Clear(protectedEnds,0,protectedEnds.Length);
    }

    public void Apply(WeaponClass source,float now,bool shielded=false)
    {
        int i=(int)source;
        var timers=shielded?protectedEnds:ends;
        timers[i]=now+tuning[i].seconds;
    }

    public float Reduction(float now)
    {
        float strongest=0;
        for(int i=0;i<ends.Length;i++) {
            float left=Math.Max(ends[i],protectedEnds[i])-now;
            if(left<=0) continue;
            // Full effect for half the duration, then a linear recovery.
            float normal=Math.Min(1f,2f*(ends[i]-now)/tuning[i].seconds);
            float reduced=Math.Min(.5f,(protectedEnds[i]-now)/tuning[i].seconds);
            float scale=Math.Max(normal,reduced);
            strongest=Math.Max(strongest,tuning[i].strength*scale);
        }
        return strongest;
    }
}
