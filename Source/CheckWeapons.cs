using System;

public static class CheckWeapons
{
    static void Check(bool test,string name) {
        if(!test) throw new Exception(name);
    }
    static void Near(float value,float expected,string name) {
        Check(Math.Abs(value-expected)<.0001f,name+" actual "+value);
    }
    // Shoot at the three Core Break opponents in isolation, at maximum cadence.
    static void CheckTtk(HarborGrid grid, WeaponProfile p, HitZone zone, int damage, params int[] shots)
    {
        var match=new CoreBreak(grid);
        match.Start();
        int hit=p.DamageAt(10,zone);
        Check(hit==damage,"near damage "+p.Class+" "+zone);
        for(int i=0;i<3;i++) {
            int target=i+3;
            Check(match.units[target].hp==200 && match.units[target].shield==25*i,"target durability");
            var gun=new WeaponState(p);
            float time=0;
            for(int j=0;j<shots[i];j++) {
                Check(match.Alive(target) && gun.Fire(time,true,true),"early kill or blocked shot");
                match.Hit(0,target,hit,p.Class,p.slowStrength,p.slowSeconds);
                if(match.Alive(target)) time=gun.Next;
            }
            Check(!match.Alive(target),"target survived");
            Near(time,(shots[i]-1)*60f/p.rpm,"time to kill");
            Console.WriteLine("{0} {1} {2} HP {3:F3}s",p.Class,zone,200+i*25,time);
        }
    }
    static void CheckSwap(WeaponProfile p) {
        Near(ReloadMotion.Clip(0),0,"ready");
        Near(ReloadMotion.Clip(1),1,"reseated");
        Near(ReloadMotion.Belt(ReloadMotion.Pickup),1,"pickup at belt");
        Near(ReloadMotion.Open(ReloadMotion.Pickup),0,"closed grip on fresh magazine");
        Near(ReloadMotion.Present(.65f),1,"lift beside receiver");
        Near(ReloadMotion.Present(.76f),0,"clear for seating");
        Near(ReloadMotion.Open(.42f),1,"open fingers after toss");
        foreach(int fps in new[]{24,30,60,120,144}) {
            bool held=true;
            int throws=0, pickups=0;
            float previous=0;
            for(int i=0;i<=Math.Ceiling(p.reloadSeconds*fps);i++) {
                float t=Math.Min(1,i/(fps*p.reloadSeconds));
                float clip=ReloadMotion.Clip(t);
                Check(clip>=previous && clip<=1,"continuous clip order");
                previous=clip;
                bool next=ReloadMotion.InHandOrGun(t);
                if(held && !next) {
                    throws++;
                    Check(ReloadMotion.Flight(t,p.reloadSeconds)>=0 && ReloadMotion.Belt(t)==0,"release before hip");
                }
                if(!held && next) {
                    pickups++;
                    Check(ReloadMotion.Belt(t)>.83f,"pickup below the frame");
                }
                held=next;
            }
            Check(held && throws==1 && pickups==1,"one magazine exchange");
        }
    }

    public static void Run(WeaponProfile spark,WeaponProfile rift,WeaponProfile rifle)
    {
        foreach(var p in new[]{spark,rift,rifle}) {
            p.Validate();
            CheckSwap(p);
            for(int i=0;i<p.metres.Length;i++)
                Check(p.DamageAt(p.metres[i],HitZone.Body)==p.damage[i],"curve point");
            Check(p.DamageAt(p.range+.01f,HitZone.Head)==0,"range cutoff");
            Check(p.Cone(1,0,true,0)<p.Cone(0,0,true,0),"ADS");
            Check(p.Cone(0,7,true,0)>p.Cone(0,4,true,0),"motion");
            Check(p.Cone(0,4,false,0)>p.Cone(0,4,true,0),"jump");
            var gun=new WeaponState(p);
            int total=0;
            float time=0;
            while(total<500) {
                if(gun.Ammo==0) {
                    if(!gun.Reload(time)) break;
                    gun.Advance(time+p.reloadSeconds-.01f);
                    Check(!gun.CanShoot && gun.Ammo==0,"early reload");
                    time+=p.reloadSeconds+.02f;
                    gun.Advance(time);
                }
                Check(gun.Fire(time,true,true),"fire");
                total++;time+=.5f;
            }
            Check(total==p.magazine+p.reserve && gun.Reserve==0,"finite ammo");
        }
        var pistol=new WeaponState(spark);
        Check(pistol.Fire(0,true,true) && !pistol.Fire(.1f,true,true),"semi cooldown");
        Check(!pistol.Fire(.4f,false,true) && pistol.Fire(.41f,true,true),"semi held");
        Check(pistol.Reload(.42f)&&!pistol.Reload(.43f),"single reload");
        pistol.Advance(2);
        Check(pistol.Ammo==12 && pistol.Reserve==34,"top-up");
        var burst=new WeaponState(rifle);
        Check(burst.Switch() && burst.Fire(0,true,true) && !burst.Switch(),"start burst");
        Check(burst.Fire(.1f,false,false) && burst.Fire(.2f,false,false),"burst after release");
        Check(!burst.Fire(.31f,true,true) && !burst.Fire(.51f,false,true),"pause and release");
        Check(burst.Ammo==21 && burst.Fire(.6f,true,true),"burst size");
        burst.Interrupt();
        Check(!burst.Fire(.8f,false,false),"interaction interrupted burst");
        foreach(int fps in new[]{30,60,120,144}) {
            foreach(var p in new[]{rift,rifle}) {
                var sim=new WeaponState(p);
                for(int frame=0;frame<fps*2;frame++) sim.Fire((float)frame/fps,frame==0,true);
                int n=p.magazine-sim.Ammo;
                Check(n==(p==rift?27:20),"cadence "+fps+" "+n);
            }
        }
        Check(rifle.DamageAt(35,HitZone.Head)==38,"interpolate before rounding");
        Check(rifle.DamageAt(10,HitZone.Body,rifle.crateFactor)==13,"crate");
        Check(rifle.DamageAt(10,HitZone.Arm)==20 && rifle.DamageAt(10,HitZone.Leg)==17,"limbs");
        Check(rift.DamageAt(10,HitZone.Body)==20 && rift.DamageAt(50,HitZone.Body)==8,"SMG balance");
        var grid=new HarborGrid(System.IO.File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
        CheckTtk(grid,spark,HitZone.Body,32,7,8,8);
        CheckTtk(grid,spark,HitZone.Head,59,4,4,5);
        CheckTtk(grid,rift,HitZone.Body,20,10,12,13);
        CheckTtk(grid,rift,HitZone.Head,30,7,8,9);
        CheckTtk(grid,rifle,HitZone.Body,23,9,10,11);
        CheckTtk(grid,rifle,HitZone.Head,40,5,6,7);
        var shield=new HitSlow();
        shield.Apply(rifle.Class,0,true,rifle.slowStrength,rifle.slowSeconds);
        Near(shield.Reduction(0),.14f,"shield reduction");
        // Temporary profiles to exercise modes not yet equipped in the shop.
        var extra=new WeaponProfile();
        foreach(var field in typeof(WeaponProfile).GetFields()) field.SetValue(extra,field.GetValue(spark));
        extra.modes=new[]{"Bolt","Charge"};extra.cycleSeconds=1;extra.chargeSeconds=2;extra.chargeFactor=3;
        extra.reserve=1;
        var test=new WeaponState(extra);
        Check(test.Fire(0,true,true)&&!test.Fire(.8f,true,true)&&test.Fire(1,true,true),"cycle");
        Check(test.Reload(1.1f),"partial reserve");
        test.Advance(3);Check(test.Ammo==11 && test.Reserve==0,"partial refill");
        Check(test.Switch() && !test.Fire(4,true,true) && test.Fire(5,false,false),"charged release");
        Near(test.Power,2,"half charge");
        Console.WriteLine("All weapon checks passed.");
    }
}
