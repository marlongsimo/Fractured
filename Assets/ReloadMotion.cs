// Phase comes from WeaponState's paused clock. The imported grip clips use a
// single out-and-back motion, so reserve the midpoint for the hand-off.
public static class ReloadMotion
{
    public const float Release=.37f,Pickup=.54f;
    static float Ramp(float t,float a,float b)=>System.Math.Max(0f,System.Math.Min(1f,(t-a)/(b-a)));
    static float Ease(float t,float a,float b) {
        float u=Ramp(t,a,b);
        return u*u*(3-2*u);
    }
    public static float Clip(float t) {
        if(t<=.20f || t>=.80f) return t;
        if(t<Release) return .20f+.28f*Ramp(t,.20f,Release);
        if(t<Pickup) return .48f+.05f*Ramp(t,Release,Pickup);
        return .53f+.27f*Ramp(t,Pickup,.80f);
    }
    public static float Flick(float t) {
        float u=Ramp(t,.27f,.41f);
        return u*u*(1-Ease(t,.41f,.51f));
    }
    public static float Belt(float t)=>Ease(t,.405f,.515f)*(1-Ease(t,Pickup,.668f));
    public static float Present(float t)=>Ease(t,Pickup,.64f)*(1-Ease(t,.66f,.755f));
    public static float Open(float t)=>Ease(t,.355f,.399f)*(1-Ease(t,.49f,Pickup));
    public static bool InHandOrGun(float t)=>t<Release || t>=Pickup;
    public static float Flight(float t,float seconds)=>(t-Release)*seconds;
}
