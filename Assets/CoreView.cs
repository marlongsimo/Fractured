using UnityEngine;
using V=System.Numerics.Vector2;

public partial class Range2080
{
    bool core=true;
    CoreBreak match;
    GameObject arena;
    CoreDeviceView device;
    SiteDisplay sites;
    float equipAt;
    readonly HeroPawn[] team=new HeroPawn[6];
    readonly WeaponProfile[] profiles=new WeaponProfile[3];
    int watch=-1;
    float beep,breakUntil,deniedUntil;
    const int Geometry=~((1<<8)|(1<<9)|(1<<30));
    static Vector3 World(V p,float y=0)=>new Vector3(p.X,y,p.Y);
    static V Flat(Vector3 p)=>new V(p.x,p.z);

    void SetupCore()
    {
        string[] ids={"Spark","Rift","Vesper72"};
        for(int i=0;i<3;i++)
            profiles[i]=JsonUtility.FromJson<WeaponProfile>(Resources.Load<TextAsset>("Weapons/"+ids[i]).text);
        arena=new GameObject("Core Break");
        for(int i=1;i<6;i++) {
            var bot=new GameObject("Hero "+i).AddComponent<HeroPawn>();
            bot.transform.SetParent(arena.transform,false);
            bot.Setup(i);
            team[i]=bot;
        }
        sites=new SiteDisplay(arena.transform);
        device=new CoreDeviceView(arena.transform);
    }

    Vector3 Aim(int i)=>i==0?transform.position+body.center*1.25f:World(match.units[i].pos,match.User==i || match.units[i].cover>match.Time?.88f:1.36f);

    void NewMatch()
    {
        match=new CoreBreak(new HarborGrid(Resources.Load<TextAsset>("NeoHarbor/Obstacles").text));
        match.EnableHeroes(selected,profiles,options.Difficulty);
        match.Sight=(i,j)=>!Physics.Linecast(Aim(i),Aim(j),Geometry);
        match.ShieldHit=(id,broken)=>{
            RangeFX.Sound(broken?"shield_break":"shield_hit",Aim(id),.58f,id!=0);
            if(id==0 && broken) breakUntil=elapsed+.8f;
            if(id!=0 && broken) {
                for(int n=0;n<8;n++) {
                    var q=Quaternion.Euler(0,45*n,0);
                    var arc=RangeFX.Burst(Aim(id)+q*Vector3.forward*.6f,new Vector3(.28f,.05f,.04f),id<3?Color.cyan:HeroArmor.Enemy,.18f);
                    arc.transform.rotation=q;
                }
            }
        };
        match.Fired=(i,j)=>BotShot(i,j,true);
        match.Missed=(i,j)=>BotShot(i,j,false);
        ResetRound();
    }

    void BotShot(int i,int j,bool landed)
    {
        Vector3 a=team[i].Muzzle,b=Aim(j);
        if(!landed) {
            var side=Vector3.Cross(Vector3.up,b-a).normalized;
            b+=side*(Random.value<.5f?-.85f:.85f);
            b+=(b-a).normalized*4;
        }
        if(Physics.Linecast(a,b,out var wall,Geometry)) b=wall.point;
        Color tint=i<3?Color.cyan:HeroArmor.Enemy;
        if((a-b).sqrMagnitude>.001f) {
            var beam=RangeFX.Burst((a+b)*.5f,new Vector3(.012f,.012f,Vector3.Distance(a,b)),tint,.055f);
            beam.transform.forward=b-a;
        }
        RangeFX.Shot(match.units[i].gun,a,true);
        if(landed && j==0) Incoming(i,a);
    }

    void RoundSpawn()
    {
        ResetFeedback();
        watch=-1;equipAt=beep=breakUntil=deniedUntil=0;
        eye.fieldOfView=65;
        weapon.Show(true);
        arena.SetActive(core);
        profile=profiles[core?match.Gun:practiceGun];
        weapon.Equip(profile.Class);
        gun=new WeaponState(profile);
        if(!core) return;
        body.enabled=false;
        transform.SetPositionAndRotation(World(match.units[0].pos,.04f),Quaternion.Euler(0,match.Attack?0:180,0));
        body.enabled=true;
        SyncCore(0);
    }

    void SyncCore(float dt)
    {
        for(int i=1;i<6;i++) {
            team[i].Sync(match,dt);
            BotSteps(i,dt);
        }
        TeamEffects();
        sites.Sync(match);
        device.Sync(match);
        if(match.State==CoreBreak.Phase.Armed && elapsed>=beep) {
            RangeFX.Sound("warn",device.AudioPosition,.46f);
            beep=elapsed+(match.Clock<6?.35f:1);
        }
        health=match.units[0].hp;
        if(health>0) return;
        body.enabled=false;
        weapon.Show(false);
        eye.fieldOfView=68;
        if(!match.Alive(watch)||Input.GetKeyDown(KeyCode.Tab)) watch=match.Spectate(watch);
        if(watch>0) {
            Transform bot=team[watch].transform;
            Vector3 from=bot.position+Vector3.up*1.65f;
            Vector3 to=from-bot.forward*2.7f+Vector3.up*1.18f;
            if(Physics.Linecast(from,to,out RaycastHit wall,Geometry)) to=wall.point+wall.normal*.12f;
            eye.transform.position=to;eye.transform.LookAt(from+bot.forward*2);
        } else {
            var center=match.Site<0?Vector3.zero:device.Position;
            eye.transform.position=center+new Vector3(0,7,-4);
            eye.transform.LookAt(center);
        }
    }

    void UpdateCore(float dt)
    {
        var before=match.State;
        if(before==CoreBreak.Phase.Complete) {
            for(int i=1;i<6;i++) team[i].Sync(match,dt);
            return;
        }
        if(before==CoreBreak.Phase.Buy) {
            int click=hud==null?0:hud.click;
            if(hud!=null) hud.click=0;
            if(click>=11 && click<=13) ChooseHero((HeroId)(click-11));
            else if(Input.GetKeyDown(KeyCode.H)) ChooseHero(NextHero);
            if(match.units[0].hero!=selected) match.SelectHero(selected);
            if(click==7 || Input.GetKeyDown(KeyCode.A)) match.ChooseSite(0);
            if(click==8 || Input.GetKeyDown(KeyCode.B)) match.ChooseSite(1);
            for(int k=0;k<3;k++) {
                if(click==1+k || Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+k))) deniedUntil=match.Select(k)?0:elapsed+1;
                if(click==4+k || Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha4+k))) deniedUntil=match.SelectShield(k)?0:elapsed+1;
            }
            if(profile!=profiles[match.Gun]) {
                profile=profiles[match.Gun];
                weapon.Equip(profile.Class);
                gun=new WeaponState(profile);
            }
            if(click==9 || Input.GetKeyDown(KeyCode.Return)) match.Start();
        }
        bool use=false;
        int previous=match.User;
        bool busy=previous==0 || elapsed<equipAt;
        if(before!=CoreBreak.Phase.Buy && match.Playing && match.Alive(0)) {
            if(!pulse && !busy && !(Input.GetKey(KeyCode.G) && match.Eligible(0))) Heal();
            Move(elapsed,dt);
            match.units[0].pos=Flat(transform.position);
            Physics.SyncTransforms();
            use=Input.GetKey(KeyCode.G) && match.Eligible(0) && body.isGrounded &&
                speed<.25f && elapsed>=dashEnd && reload==0 && Mathf.Abs(transform.position.y)<.35f;
            if(!use && !busy) Shoot(elapsed,dt); else gun.Interrupt();
        }
        match.units[0].reloadEnd=match.Time+Mathf.Max(0,gun.ReloadEnd-elapsed);
        match.Tick(dt,use);
        if(previous==0 && match.User!=0) equipAt=elapsed+.35f;
        if(match.User>=0 && match.User!=previous) {
            var at=World(CoreBreak.Sites[match.Near(match.User)],.25f);
            RangeFX.Sound("warn",at,.55f);
            match.Hear(match.User,14);
        }
        if(before==CoreBreak.Phase.Buy && match.Playing) Pointer(false);
        if(before==CoreBreak.Phase.Buy && match.Playing && match.ShieldTier>0)
            RangeFX.Sound("shield_equip",transform.position,.6f,false);
        if(before==CoreBreak.Phase.Result && match.State==CoreBreak.Phase.Buy) {
            ResetRound(); return;
        }
        if(match.State!=before && match.State==CoreBreak.Phase.Armed)
            RangeFX.Sound("crit",transform.position,.75f,false);
        SyncCore(dt);
    }

    void Hear(float t,float radius)
    {
        if(core) {
            match.units[0].pos=Flat(transform.position);
            match.Hear(0,radius);
        } else squad.Hear(t,transform.position,radius);
    }
}
