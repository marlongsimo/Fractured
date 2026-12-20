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
    struct Effect {
        public float end, strength, seconds;
    }
    readonly Effect[] effects=new Effect[tuning.Length*2];
    public void Clear() => Array.Clear(effects,0,effects.Length);

    public void Apply(WeaponClass source,float now,bool shielded=false,float strength=-1,float seconds=0)
    {
        int i=(int)source;
        if(seconds<=0) seconds=tuning[i].seconds;
        if(strength<0) strength=tuning[i].strength;
        effects[i+(shielded?tuning.Length:0)]=new Effect {
            end=now+seconds,seconds=seconds,strength=shielded?strength*.5f:strength
        };
    }

    public float Reduction(float now)
    {
        float strongest=0;
        foreach(var effect in effects) {
            if(effect.end<=now || effect.seconds<=0) continue;
            float scale=Math.Min(1f,2*(effect.end-now)/effect.seconds);
            strongest=Math.Max(strongest,effect.strength*scale);
        }
        return strongest;
    }
}
