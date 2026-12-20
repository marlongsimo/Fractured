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
    readonly RelayDrone[] team=new RelayDrone[6];
    readonly WeaponProfile[] profiles=new WeaponProfile[3];
    int watch=-1;
    float beep,breakUntil,deniedUntil;
    readonly ShieldCells[] shields=new ShieldCells[6];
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
            var bot=new GameObject("Relay "+i).AddComponent<RelayDrone>();
            bot.transform.SetParent(arena.transform,false);
            bot.Ally=i<3;
            bot.Setup();
            team[i]=bot;
            if(i%3!=0) shields[i]=ShieldMount.Attach(bot.transform,new Vector3(0,1.4f,-.285f),Vector3.back,0);
        }
        sites=new SiteDisplay(arena.transform);
        device=new CoreDeviceView(arena.transform);
    }

    Vector3 Aim(int i)=>i==0?transform.position+body.center*1.25f:World(match.units[i].pos,1.36f);

    void NewMatch()
    {
        match=new CoreBreak(new HarborGrid(Resources.Load<TextAsset>("NeoHarbor/Obstacles").text));
        match.Sight=(i,j)=>!Physics.Linecast(Aim(i),Aim(j),Geometry);
        match.ShieldHit=(id,broken)=>{
            RangeFX.Sound(broken?"shield_break":"shield_hit",Aim(id),.58f,id!=0);
            if(id==0 && broken) breakUntil=elapsed+.8f;
            if(id!=0 && broken) {
                for(int n=0;n<8;n++) {
                    var q=Quaternion.Euler(0,45*n,0);
                    var arc=RangeFX.Spark(null,Aim(id)+q*Vector3.forward*.6f,new Vector3(.28f,.05f,.04f),Color.cyan);
                    arc.transform.rotation=q;
                    Destroy(arc,.18f);
                }
            }
        };
        match.Fired=(i,j)=>{
            var a=Aim(i); var b=Aim(j);
            var beam=RangeFX.Spark(null,(a+b)*.5f,new Vector3(.025f,.025f,Vector3.Distance(a,b)),i<3?Color.cyan:Color.red);
            if((a-b).sqrMagnitude>.001f) beam.transform.forward=b-a;
            Destroy(beam,.085f);
            RangeFX.Sound("laser",a,.55f);
            if(j>0) team[j].Flash(elapsed+.12f);
            else if(match.units[0].shield<25) hurt=elapsed+.3f;
        };
        ResetRound();
    }

    void RoundSpawn()
    {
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
        for(int i=1;i<6;i++) team[i].Flash(0);
        SyncCore();
    }

    void SyncCore()
    {
        for(int i=1;i<6;i++) {
            var a=match.units[i];var d=team[i];
            d.gameObject.SetActive(a.hp>0);
            d.transform.position=World(a.pos);
            d.Face(a.target>=0?Aim(a.target):World(a.goal));
            d.Illuminate(elapsed,i==match.User);
            if(shields[i]) shields[i].SetPoints(a.shield);
        }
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
        if(before==CoreBreak.Phase.Complete) return;
        if(before==CoreBreak.Phase.Buy) {
            int click=hud==null?0:hud.click;
            if(hud!=null) hud.click=0;
            if(click>=11 && click<=13) ChooseHero((HeroId)(click-11));
            else if(Input.GetKeyDown(KeyCode.H)) ChooseHero(NextHero);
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
        SyncCore();
    }

    void Hear(float t,float radius)
    {
        if(core) {
            match.units[0].pos=Flat(transform.position);
            match.Hear(0,radius);
        } else squad.Hear(t,transform.position,radius);
    }
}
