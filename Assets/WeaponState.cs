using System;

// Round-local gun state. All timestamps use the paused game clock.
public sealed class WeaponState
{
    public readonly WeaponProfile Profile;
    public int Ammo {get;private set;}
    public int Reserve {get;private set;}
    public float ReloadEnd {get;private set;}
    public float Next {get;private set;}
    public int PatternIndex {get;private set;}
    public float Power {get;private set;}
    public bool CanShoot=>Ammo>0 && ReloadEnd==0;
    int mode, pending;
    float charging=-1,last=-10;
    bool continuous;
    public string Mode=>Profile.modes[mode];
    public string Label {
        get {
            switch(Mode) {
                case "Semi":return "HALBAUTO";
                case "Auto":return "AUTO";
                case "Burst":return Profile.burstSize+"ER-SALVE";
                case "Bolt":return "REPETIERER";
                default:return "AUFLADEN";
            }
        }
    }

    public WeaponState(WeaponProfile p)
    {
        p.Validate();
        Profile=p;Ammo=p.magazine;Reserve=p.reserve;
    }
    public void Interrupt()
    {
        pending=0; charging=-1; continuous=false;
    }
    public bool Switch()
    {
        if(Profile.modes.Length<2 || ReloadEnd>0 || pending>0) return false;
        Interrupt();
        mode=(mode+1)%Profile.modes.Length;
        return true;
    }
    public bool Reload(float now)
    {
        if(Reserve==0 || Ammo==Profile.magazine || ReloadEnd>0) return false;
        Interrupt();
        ReloadEnd=now+Profile.reloadSeconds;
        return true;
    }
    public void Advance(float now)
    {
        if(ReloadEnd==0 || now<ReloadEnd) return;
        int n=Math.Min(Profile.magazine-Ammo,Reserve);
        Ammo+=n;Reserve-=n;ReloadEnd=0;
    }
    public float Charge(float now)=>charging<0?0:Math.Min(1,(now-charging)/Profile.chargeSeconds);

    public bool Fire(float now,bool pressed,bool held)
    {
        if(!CanShoot) return false;
        if(!held) continuous=false;
        if(now+.00001f<Next) return false;
        Power=1;
        bool chain=continuous || pending>0;
        switch(Mode) {
            case "Auto":
                if(!held && !pressed) return false;
                continuous=held;
                break;
            case "Burst":
                if(pending==0) {
                    if(!pressed) return false;
                    pending=Math.Min(Ammo,Profile.burstSize);
                }
                pending--;
                break;
            case "Charge":
                if(pressed) charging=now;
                if(charging<0 || held) return false;
                Power=1+Charge(now)*(Profile.chargeFactor-1);
                charging=-1;
                break;
            default:
                if(!pressed) return false;
                break;
        }
        PatternIndex=now-last>Profile.Interval+.2f?0:PatternIndex+1;
        float interval=Mode=="Bolt"?Math.Max(Profile.Interval,Profile.cycleSeconds):Profile.Interval;
        // Preserve fractional frames under sustained fire without banking idle time.
        Next=(chain?Math.Max(Next,now-interval*.75f):now)+interval;
        if(Mode=="Burst" && pending==0) Next+=Profile.burstPause;
        last=now;
        Ammo--;
        return true;
    }
}
