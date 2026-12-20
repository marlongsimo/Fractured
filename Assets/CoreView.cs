using UnityEngine;
using V=System.Numerics.Vector2;

public partial class Range2080
{
    bool core=true;
    CoreBreak match;
    GameObject arena,device;
    readonly RelayDrone[] team=new RelayDrone[6];
    readonly WeaponProfile[] profiles=new WeaponProfile[3];
    int watch=-1;
    float beep;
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
        }
        Color gold=new Color(1,.63f,.08f);
        foreach(var site in CoreBreak.Sites) {
            for(int j=0;j<36;j++) {
                Quaternion angle=Quaternion.Euler(0,10*j,0);
                RangeFX.Spark(arena.transform,World(site,.055f)+angle*Vector3.forward*CoreBreak.Radius,
                    new Vector3(.225f,.06f,.085f),gold).transform.rotation=angle;
            }
        }
        device=RangeFX.Spark(arena.transform,Vector3.zero,new Vector3(.45f,.85f,.45f),gold);
        RangeFX.Spark(device.transform,Vector3.up*.39f,new Vector3(1.12f,.1f,1.12f),Color.cyan);
    }

    Vector3 Aim(int i)=>i==0?transform.position+body.center*1.25f:World(match.units[i].pos,1.36f);

    void NewMatch()
    {
        match=new CoreBreak(new HarborGrid(Resources.Load<TextAsset>("NeoHarbor/Obstacles").text));
        match.Sight=(i,j)=>!Physics.Linecast(Aim(i),Aim(j),Geometry);
        match.Fired=(i,j)=>{
            var a=Aim(i); var b=Aim(j);
            var beam=RangeFX.Spark(null,(a+b)*.5f,new Vector3(.025f,.025f,Vector3.Distance(a,b)),i<3?Color.cyan:Color.red);
            if((a-b).sqrMagnitude>.001f) beam.transform.forward=b-a;
            Destroy(beam,.085f);
            RangeFX.Sound("laser",a,.55f);
            if(j>0) team[j].Flash(elapsed+.12f);
            else {hurt=elapsed+.3f;slow.Apply(i%3==0?WeaponClass.Rifle:i%3==1?WeaponClass.SMG:WeaponClass.Sniper,elapsed);}
        };
        ResetRound();
    }

    void RoundSpawn()
    {
        watch=-1;beep=0;
        eye.fieldOfView=65;
        weapon.Show(true);
        arena.SetActive(core);
        profile=profiles[core?match.Gun:2];
        ammo=profile.magazine;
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
        }
        device.SetActive(match.Site>=0);
        if(match.Site>=0) device.transform.position=World(CoreBreak.Sites[match.Site],.43f);
        if(match.State==CoreBreak.Phase.Armed && elapsed>=beep) {
            RangeFX.Sound("warn",device.transform.position,.46f);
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
            var center=match.Site<0?Vector3.zero:device.transform.position;
            eye.transform.position=center+new Vector3(0,7,-4);
            eye.transform.LookAt(center);
        }
    }

    void UpdateCore(float dt)
    {
        var before=match.State;
        if(before==CoreBreak.Phase.Complete) return;
        if(before==CoreBreak.Phase.Buy) {
            if(Input.GetKeyDown(KeyCode.A)) match.ChooseSite(0);
            if(Input.GetKeyDown(KeyCode.B)) match.ChooseSite(1);
            for(int k=0;k<3;k++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+k))) match.Select(k);
            profile=profiles[match.Gun]; ammo=profile.magazine;
            if(Input.GetKeyDown(KeyCode.Return)) match.Start();
        }
        bool use=false;
        if(match.Playing && match.Alive(0)) {
            if(Input.GetKeyDown(KeyCode.Q) && elapsed>=healAt && health<200) {
                match.units[0].hp=Mathf.Min(200,health+65);healAt=elapsed+10;
            }
            Move(elapsed,dt);
            match.units[0].pos=Flat(transform.position);
            Physics.SyncTransforms();
            use=Input.GetKey(KeyCode.G) && match.Eligible(0) && body.isGrounded &&
                speed<.25f && reload==0 && Mathf.Abs(transform.position.y)<.35f;
            if(!use) Shoot(elapsed,dt);
        }
        match.Tick(dt,use);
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

    bool CoreHud(float w,float h,float s,Color mint,Color dark,Color coral,
        System.Action<float,float,string,int,Color> text)
    {
        float x=w/2,y=h/2;
        bool armed=match.State==CoreBreak.Phase.Armed;
        Bar(x-190*s,15*s,380*s,61*s,dark);
        text(x,33*s,$"{match.Wins}    /    RUNDE {match.Round}    /    {match.Losses}",19,Color.white);
        string side=match.Attack?"ANGRIFF":"VERTEIDIGUNG";
        string site=match.Site==0?"A":"B";
        text(x,58*s,(armed?"KERN "+site:side)+"     "+Mathf.CeilToInt(match.Clock)+" s",16,armed?coral:mint);
        Bar(w-261*s,22*s,237*s,40*s,dark);
        text(w-143*s,42*s,$"TEAM  {match.Count(0)}    /    {match.Count(3)}  GEGNER",16,mint);
        if(Cursor.lockState!=CursorLockMode.Locked) {
            Bar(x-245*s,y-40*s,490*s,80*s,dark);
            text(x,y-12*s,"CORE BREAK   /   KLICK ZUM SPIELEN",22,mint);
            text(x,y+17*s,"F   Modus wechseln      V   VEX",16,Color.white);
            return true;
        }
        if(match.State==CoreBreak.Phase.Buy) {
            Bar(x-285*s,y-160*s,570*s,320*s,dark);
            text(x,y-125*s,"KAUFPHASE     /     "+match.Credits+" CR",24,mint);
            for(int i=0;i<3;i++) {
                string kind=i==0?"Pistole":i==1?"MP":"Sturmgewehr";
                string row=$"{i+1}     {CoreBreak.Names[i]}    {kind}    {CoreBreak.Prices[i]} CR";
                text(x,y+(-67+42*i)*s,(match.Gun==i?"►  ":"")+row,19,
                    match.Gun==i?mint:match.Credits<CoreBreak.Prices[i]?Color.gray:Color.white);
            }
            if(match.Attack) text(x,y+52*s,"Teamziel   [A] / [B]     →     "+(match.Plan==0?"A":"B"),16,mint);
            text(x,y+79*s,"1 – 3 wählen     /     Enter startet die Runde",17,Color.white);
            text(x,y+119*s,match.Attack?"Bei A oder B stehen und G zum Platzieren halten":"A und B verteidigen. G zum Entschärfen halten",16,mint);
            return true;
        }
        if(!match.Playing) {
            Bar(x-300*s,y-68*s,600*s,136*s,dark);
            bool over=match.State==CoreBreak.Phase.Complete;
            text(x,y-20*s,over?(match.Wins==7?"MATCH GEWONNEN":"MATCH VERLOREN"):match.Result,23,mint);
            text(x,y+22*s,over?"T   Neues Match":match.Round==6?"Seitenwechsel":"Nächste Runde in "+Mathf.CeilToInt(match.Clock)+" s",17,Color.white);
            return true;
        }
        for(int i=0;i<2;i++) {
            if(armed && match.Site!=i) continue;
            var p=eye.WorldToScreenPoint(World(CoreBreak.Sites[i],2.65f));
            float u=p.z>0?Mathf.Clamp(p.x,42*s,w-42*s):(p.x>x?42*s:w-42*s);
            float v=p.z>0?Mathf.Clamp(h-p.y,110*s,h-136*s):h*.38f;
            Bar(u-35*s,v-14*s,70*s,28*s,dark);
            text(u,v,(i==0?"A":"B")+"  "+Mathf.RoundToInt(V.Distance(Flat(eye.transform.position),CoreBreak.Sites[i]))+" m",15,Color.yellow);
        }
        if(match.User>=0 || match.Eligible(0)) {
            Bar(x-170*s,h*.69f,340*s,50*s,dark);
            string action=armed?"Entschärfen":"Platzieren";
            text(x,h*.69f+20*s,match.User<0?"Stillstehen + G halten":(match.User<3?"Team   ":"Gegner   ")+action,18,mint);
            Bar(x-155*s,h*.69f+40*s,310*s*match.Progress/(armed?CoreBreak.Defuse:CoreBreak.Plant),5*s,mint);
        }
        if(!match.Alive(0)) {
            Bar(x-210*s,h-85*s,420*s,50*s,dark);
            text(x,h-60*s,watch<0?"Kernkamera":$"ZUSCHAUER   /   Relay {watch}     Tab wechseln",18,mint);
            return true;
        }
        return false;
    }
}
