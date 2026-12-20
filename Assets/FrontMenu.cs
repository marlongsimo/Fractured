using UnityEngine;
using static HudLayout;

public partial class Range2080
{
    HeroId frontHero;
    int frontMode;

    void UpdateFront()
    {
        int click=hud==null?0:hud.click;
        if(hud!=null) hud.click=0;
        if(click==36) { OpenSettings(); return; }
        if(click==37) { QuitGame(); return; }

        if(click>=33 && click<=35) frontHero=(HeroId)(click-33);
        if(Input.GetKeyDown(KeyCode.LeftArrow)) frontHero=(HeroId)(((int)frontHero+2)%3);
        if(Input.GetKeyDown(KeyCode.RightArrow)) frontHero=(HeroId)(((int)frontHero+1)%3);

        if(Input.GetKeyDown(KeyCode.UpArrow)) frontMode=(frontMode+2)%3;
        if(Input.GetKeyDown(KeyCode.DownArrow)) frontMode=(frontMode+1)%3;
        bool launch=click>=30 && click<=32;
        if(launch) frontMode=click-30;
        if(launch || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            StartMode(frontMode,frontHero);
    }

    void FrontOption(CombatHud u,float x,float y,float step,int id,string title,string hint)
    {
        float top=y+182+step*id;
        u.Button(30+id,x,top,390,title,frontMode==id);
        u.Txt(x,top+72,hint,17,Fog);
    }

    static void FrontAbility(CombatHud u,float bottom,string accent,float left,string key,string text)
    {
        u.Box(left,bottom-55,30,30,accent);
        u.Title(left+15,bottom-41,key,21,Ink,1);
        u.Txt(left+41,bottom-41,text,18);
    }

    void DrawFront(CombatHud u)
    {
        // HudLayout guarantees at least 1280 x 720. Preserve the 3:2 hero renders.
        float width=Mathf.Min(960,Mathf.Min(u.W-568,(u.H-248)*1.5f));
        float height=width/1.5f;
        float x=(u.W-width-438)/2, y=(u.H-height-150)/2;
        float right=x+438, bottom=y+height, edge=right+width;
        bool lyraPick=frontHero==HeroId.Lyra, pulsePick=frontHero==HeroId.Pulse;
        string accent=lyraPick?Mint:pulsePick?"FFBF61":Sky;
        string hero=lyraPick?"LYRA":pulsePick?"PULSE":"VEX";
        string role=lyraPick?"SUPPORT":pulsePick?"AUFKLÄRUNG":"DUELLANT";
        string first=lyraPick?"Schutzimpuls":pulsePick?"Scanprojektil":"Dash";
        string second=lyraPick?"Heildrohne":pulsePick?"Bewegungsmelder":"Selbstheilung";

        u.Box(0,0,u.W,u.H,Ink);
        u.Box(x,y+3,64,64,Mint,"Mark");
        u.Title(x+79,y+33,"FRACTURED",60);
        u.Txt(x,y+94,"NEO HARBOR     /     LOKALES SPIEL",16,Fog);
        u.Box(x,y+120,390,1,Line);
        u.Title(x,y+155,"SPIELMODUS",21);
        u.Txt(x+390,y+155,"ENTER   SPIELEN",14,Mint,2);

        float step=(height-178)/3;
        FrontOption(u,x,y,step,0,"CORE BREAK","3v3 mit VEX, Lyra und Pulse. Ziel sind 7 Siege.");
        FrontOption(u,x,y,step,1,"TRAINING","Zerstöre fünf Drohnen in 60 Sekunden.");
        FrontOption(u,x,y,step,2,"ERKUNDUNG","Teste Waffen und Laufwege ohne Zeitdruck.");

        u.Box(right,y,width,height,White,lyraPick?"HeroLyra":pulsePick?"HeroPulse":"HeroVex");
        u.Box(right,y,5,58,accent);
        u.Box(right+5,y,168,58,Panel);
        u.Title(right+22,y+28,"HELD   /   0"+((int)frontHero+1),22,accent);
        u.Box(right,bottom-80,width,80,Panel);
        u.Title(right+22,bottom-50,hero,39);
        u.Txt(right+23,bottom-20,role,14,accent);
        FrontAbility(u,bottom,accent,edge-446,"E",first);
        FrontAbility(u,bottom,accent,edge-240,"Q",second);

        float tabs=bottom+22, w=(width-20)/3;
        u.Button(33,right,tabs,w,"VEX",frontHero==HeroId.Vex);
        u.Button(34,right+w+10,tabs,w,"LYRA",lyraPick);
        u.Button(35,right+2*w+20,tabs,w,"PULSE",pulsePick);
        u.Button(36,x,tabs,228,"EINSTELLUNGEN",false);
        u.Button(37,x+238,tabs,152,"BEENDEN",false);
        u.Box(x,bottom+101,edge-x,1,Line);
        u.Txt(x,bottom+130,"FRACTURED    /    "+VersionLabel,15,Fog);
        u.Txt(edge,bottom+130,"Pfeiltasten hoch / runter    Modus          Links / rechts    Held",16,Fog,2);
    }
}
