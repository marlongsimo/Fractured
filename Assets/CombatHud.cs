using UnityEngine;
using System.Collections.Generic;
using static HudLayout;

sealed class CombatHud : HudLayout
{
    readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
    readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
    readonly Font regular=Resources.Load<Font>("Hud/Barlow-SemiBold");
    readonly Font bold=Resources.Load<Font>("Hud/BarlowCondensed-Bold");
    readonly GUIStyle style=new GUIStyle();
    float scale;
    public int click;
    public void Begin() {
        scale=Mathf.Max(.01f,Mathf.Min(Screen.width/1280f,Screen.height/720f));
        W=Screen.width/scale;H=Screen.height/scale;
    }
    Color Tint(string hex) {
        if(!colors.TryGetValue(hex,out var color)) {
            ColorUtility.TryParseHtmlString("#"+hex,out color);
            colors[hex]=color;
        }
        return color;
    }
    Rect Area(float x,float y,float w,float h)=>new Rect(x*scale,y*scale,w*scale,h*scale);
    protected override bool Target(int id,float x,float y,float w,float h) {
        var e=Event.current;
        if(!Area(x,y,w,h).Contains(e.mousePosition)) return false;
        if(e.type==EventType.MouseDown && e.button==0) { click=id; e.Use(); }
        return true;
    }
    protected override void Paint(float x,float y,float w,float h,string tint,string icon) {
        if(Event.current.type!=EventType.Repaint) return;
        Texture2D texture=Texture2D.whiteTexture;
        if(icon!=null && !art.TryGetValue(icon,out texture))
            art[icon]=texture=Resources.Load<Texture2D>("Hud/"+icon);
        if(!texture) return;
        GUI.color=Tint(tint);
        GUI.DrawTexture(Area(x,y,w,h),texture);
        GUI.color=Color.white;
    }
    protected override void Label(float x,float y,string value,int size,string tint,int align,bool display) {
        if(Event.current.type!=EventType.Repaint) return;
        style.font=display?bold:regular;
        style.fontSize=Mathf.Max(8,Mathf.RoundToInt(size*scale));
        style.alignment=align==1?TextAnchor.MiddleCenter:align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        style.normal.textColor=Tint(tint);
        GUI.Label(Area(x-400*align,y-size,800,2*size),value,style);
    }
}

public partial class Range2080
{
    CombatHud hud;
    bool paused,waitForRelease;
    bool Buying=>core && match.State==CoreBreak.Phase.Buy;
    void Pointer(bool free) {
        var mode=free?CursorLockMode.None:CursorLockMode.Locked;
        if(Cursor.lockState!=mode) Cursor.lockState=mode;
        Cursor.visible=free;
        waitForRelease=!free && Input.GetMouseButton(0);
    }
    void OnGUI() {
        if(match==null || gun==null) return;
        if(hud==null) hud=new CombatHud();
        var u=hud;
        u.Begin();
        u.Hero=selected;
        float x=u.W/2,y=u.H/2;
        if(settings) { options.Draw(u);return; }
        if(front) {
            DrawFront(u);
            if(launchError!=null) u.Txt(x,18,launchError,17,Red,1);
            return;
        }
        if(options.ShowFps && frameSeconds>0)
            u.Txt(u.W-12,14,Mathf.RoundToInt(1/frameSeconds)+" FPS",14,Mint,2);
        if(weapon.vex.Showing) {
            u.Brand(pulse?"PULSE    /    AUFKLÄRUNG":lyra?"LYRA    /    SUPPORT":"VEX    /    DUELLANT");
            u.Box(x-340,u.H-85,680,68,Panel);
            u.Title(x,u.H-66,weapon.vex.PoseName,23,Mint,1);
            u.Txt(x,u.H-37,"A / D   Drehen       Pfeiltasten links / rechts   Clip       Leertaste   Wiederholen       V   Zurück",16,White,1);
            return;
        }
        if(paused || ended) {
            u.Box(0,0,u.W,u.H,"05111FDB");
            u.Box(x-24,y-220,48,48,Mint,"Mark");
            u.Title(x,y-113,ended?(squad.Score>=5?"SEKTOR GESICHERT":"MISSION GESCHEITERT"):"PAUSE",52,White,1);
            u.Button(10,x-152,y-56,304,ended?"NEUSTART    /    T":"WEITERSPIELEN    /    ESC",true);
            if(!ended) u.Button(20,x-152,y+8,304,"EINSTELLUNGEN",false);
            u.Button(21,x-152,y+(ended?8:72),304,"HAUPTMENÜ",false);
            u.Button(22,x-152,y+(ended?72:136),304,"SPIEL BEENDEN",false);
            if(!ended) u.Txt(x,y+226,"Beim Verlassen endet die aktuelle Partie.",16,Fog,1);
            return;
        }
        if(Buying) { u.Shop(match,profiles,elapsed<deniedUntil); return; }
        if(Event.current.type!=EventType.Repaint) return;
        if(core) {
            u.Score(match);
            if(!match.Playing) {
                bool over=match.State==CoreBreak.Phase.Complete;
                u.Box(0,y-76,u.W,152,Panel);
                u.Title(x,y-20,over?(match.Wins==7?"MATCH GEWONNEN":"MATCH VERLOREN"):match.Result.ToUpperInvariant(),39,White,1);
                u.Txt(x,y+33,over?"T   Neues Match      ESC   Menü":(match.Round==6?"Seitenwechsel":"Nächste Runde")+" in "+Mathf.CeilToInt(match.Clock)+" s",19,Mint,1);
                return;
            }
            for(int i=1;i<=2;i++) {
                var ally=match.units[i];
                float row=89+(i-1)*30;
                u.Box(30,row,198,28,Panel);
                u.Txt(42,row+14,HeroName(i),15,match.Alive(i)?Mint:Fog);
                if(match.Alive(i) && ally.skill=="Heal" && ally.skillTarget==0 && match.Time-ally.skillAt<1)
                    u.Title(42,168,"LYRA   +   HEILUNG",16,Mint);
                u.Txt(216,row+14,match.Alive(i)?ally.hp+" LP    +"+(ally.shield+LyraGuard.Points(match,i)):"AUS",15,White,2);
            }
            if(match.Alive(0) && match.units[0].revealUntil>match.Time)
                u.Title(x,124,"GEORTET",18,Red,1);
            bool armed=match.State==CoreBreak.Phase.Armed;
            for(int i=0;i<2;i++) {
                if(armed && match.Site!=i) continue;
                var point=World(CoreBreak.Sites[i],2.65f);
                var p=eye.WorldToScreenPoint(point);
                float a=p.z>0?Mathf.Clamp(p.x/Screen.width*u.W,68,u.W-68):(p.x>Screen.width*.5f?68:u.W-68);
                float b=p.z>0?Mathf.Clamp(u.H-p.y/Screen.height*u.H,132,u.H-172):u.H*.36f+i*48;
                if(Mathf.Abs(a-x)<80 && Mathf.Abs(b-y)<68) b=y-82;
                u.Marker(a,b,i,Mathf.RoundToInt(System.Numerics.Vector2.Distance(Flat(eye.transform.position),CoreBreak.Sites[i])),armed);
            }
            if(match.User>=0 || match.Eligible(0)) {
                string action=armed?"ENTSCHÄRFEN":"PLATZIEREN";
                int who=match.User;
                u.Objective(who<0?"STILLSTEHEN    /    G HALTEN":(who==0?"":who<3?"TEAM    /    ":"GEGNER    /    ")+action,
                    who<0?-1:match.Progress/(armed?CoreBreak.Defuse:CoreBreak.Plant),who>=3?Orange:Lime);
            }
            if(!match.Alive(0)) {
                u.Box(x-200,u.H-94,400,54,Panel);
                u.Title(x,u.H-68,watch<0?"KERNKAMERA":HeroName(watch)+"      /      TAB   WECHSELN",22,Mint,1);
                return;
            }
        } else {
            u.Box(u.W-251,25,221,42,Panel);
            u.Txt(u.W-140,46,"H   Held wechseln",16,Mint,1);
            u.Brand(explore?"ERKUNDUNG":"TRAINING");
            u.Box(x-165,25,330,50,Panel);
            u.Title(x,49,explore?"F    /    CORE BREAK":$"RELAY   {squad.Score} / 5      {Mathf.Max(0,Mathf.CeilToInt(60-elapsed))} s",23,White,1);
            if(!explore && showAI) for(int i=0;i<3;i++) {
                u.Box(30,90+i*35,290,32,Panel);
                u.Txt(43,106+i*35,"R"+(i+1)+"    "+squad.Status(i),15,Mint);
            }
            if(!explore && squad.Warning) u.Objective("AUSWEICHEN",-1,Red);
        }
        string stance=!body.isGrounded?"LUFT":crouch?"GEDUCKT":ads?"VISIER":speed<.1f?"STAND":sprint?"SPRINT":"GEHEN";
        int penalty=Mathf.RoundToInt(100*Penalty(elapsed));
        if(penalty>0 && elapsed>=dashEnd) stance+="     TEMPO -"+penalty+" %";
        u.Vitals(health,core?match.ShieldTier:0,core?match.units[0].shield:0,core && elapsed<breakUntil,elapsed<hurt,stance,noise,ready-elapsed,healAt-elapsed);
        if(pulse || core) ReconHud(u);
        if(Protection>0) u.GuardBar(Protection);
        if(lyra && (!core || match.User!=0)) {
            if(elapsed<feedbackUntil) u.HealHint(feedback);
            else if(healCandidate>=0) u.HealHint("Q    "+(healCandidate==0?"Lyra":HeroName(healCandidate))
                +"    /    "+match.units[healCandidate].hp+" LP");
        }
        u.Ammo(core?match.Gun:practiceGun,gun,elapsed);
        DrawFeedback(u);
        if(core && match.User==0) return;
        float gap=Mathf.Max(6,Mathf.Tan(cone*Mathf.Deg2Rad)*y/Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad));
        u.Reticle(gap,focus,elapsed<hit?damage:0,critical);
    }
}
