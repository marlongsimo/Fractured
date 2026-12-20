using UnityEngine;
using static HudLayout;

// One committed snapshot and one editable copy. Closing the menu with Escape
// leaves PlayerPrefs and the active match unchanged.
internal sealed class GameOptions
{
    const string Key="Fractured.Options.";
    static readonly Vector2Int[] sizes={
        new Vector2Int(1280,720),new Vector2Int(1280,800),new Vector2Int(1440,900),
        new Vector2Int(1600,900),new Vector2Int(1680,1050),new Vector2Int(1920,1080),
        new Vector2Int(1920,1200),new Vector2Int(2560,1440),new Vector2Int(2560,1600)
    };
    static readonly int[] caps={30,60,90,120,144,-1};
    static readonly string[] qualityNames={"NIEDRIG","MITTEL","HOCH"};
    static readonly string[] qualityNotes={
        "Weniger Texturdetails, keine Schatten und keine Kantenglättung.",
        "Volle Texturdetails, harte Schatten und 2× Kantenglättung.",
        "Volle Texturdetails, weiche Schatten und 4× Kantenglättung."
    };
    struct Settings {
        public int resolution,quality,cap,volume,mouse,difficulty;
        public bool fullscreen,fps;
    }
    Settings current=Defaults(),draft=Defaults();
    public float Sensitivity=>current.mouse*.05f;
    public int Difficulty=>current.difficulty;
    public bool ShowFps=>current.fps;

    // Resolution zero follows the desktop in fullscreen and uses a smaller
    // window of matching aspect ratio when windowed.
    static Settings Defaults()=>new Settings {
        difficulty=1,fullscreen=true,quality=1,cap=1,volume=100,mouse=20
    };
    static int Read(string id,int initial,int min,int max) =>
        Mathf.Clamp(PlayerPrefs.GetInt(Key+id,initial),min,max);

    public void Load() {
        current=Defaults();
        current.resolution=Read("Resolution",0,0,sizes.Length);
        current.fullscreen=Read("Fullscreen",Screen.fullScreen?1:0,0,1)==1;
        current.quality=Read("Quality",current.quality,0,2);
        current.cap=Read("FrameLimit",current.cap,0,caps.Length-1);
        current.fps=Read("ShowFps",0,0,1)==1;
        current.volume=Read("Volume",current.volume,0,100);
        current.difficulty=Read("Difficulty",1,0,2);
        current.mouse=Read("Mouse",current.mouse,2,60);
        Apply(PlayerPrefs.HasKey(Key+"Resolution"));
        Begin();
    }
    public void Begin()=>draft=current;

    void Apply(bool changeScreen) {
        AudioListener.volume=current.volume/100f;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=caps[current.cap];
        // The prototype may have only one Unity quality level.
        int q=current.quality;
        QualitySettings.globalTextureMipmapLimit=q==0?1:0;
        QualitySettings.antiAliasing=q==0?0:q==1?2:4;
        QualitySettings.anisotropicFiltering=q==0?AnisotropicFiltering.Disable:
            q==1?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
        QualitySettings.shadows=q==0?ShadowQuality.Disable:q==1?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowDistance=q==0?0:q==1?25:60;
        QualitySettings.lodBias=q==0 ? .7f:q==1?1f:1.6f;
        if(!changeScreen || Application.isEditor) return;
        var size=OutputSize(current);
        Screen.SetResolution(size.x,size.y,current.fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
    }

    static Vector2Int OutputSize(Settings settings) {
        int width=Display.main.systemWidth,height=Display.main.systemHeight;
        if(width<=0 || height<=0) { width=Screen.width;height=Screen.height; }
        var size=settings.resolution==0?new Vector2Int(width,height):sizes[settings.resolution-1];
        // Keep a window's title bar accessible after moving to a smaller display.
        if(!settings.fullscreen) {
            float scale=settings.resolution==0 ? .8f:Mathf.Min(1f,Mathf.Min((width-24f)/size.x,(height-64f)/size.y));
            size=new Vector2Int(Mathf.RoundToInt(size.x*scale),Mathf.RoundToInt(size.y*scale));
        }
        return size;
    }

    void Commit() {
        bool changeScreen=current.resolution!=draft.resolution || current.fullscreen!=draft.fullscreen;
        current=draft;
        if(changeScreen || PlayerPrefs.HasKey(Key+"Resolution"))
            PlayerPrefs.SetInt(Key+"Resolution",current.resolution);
        PlayerPrefs.SetInt(Key+"Fullscreen",current.fullscreen?1:0);
        PlayerPrefs.SetInt(Key+"Quality",current.quality);
        PlayerPrefs.SetInt(Key+"FrameLimit",current.cap);
        PlayerPrefs.SetInt(Key+"ShowFps",current.fps?1:0);
        PlayerPrefs.SetInt(Key+"Volume",current.volume);
        PlayerPrefs.SetInt(Key+"Mouse",current.mouse);
        PlayerPrefs.SetInt(Key+"Difficulty",current.difficulty);
        PlayerPrefs.Save();
        Apply(changeScreen);
    }

    public bool Handle(int click) {
        switch(click) {
            case 100: Begin();return true;
            case 101: Commit();return true;
            case 102: draft=Defaults();break;
            case 110: case 111:
                int count=sizes.Length+1;
                draft.resolution=(draft.resolution+(click==110?-1:1)+count)%count;
                break;
            case 112: case 113: draft.fullscreen=click==113;break;
            case 114: case 115: case 116: draft.quality=click-114;break;
            case 120: case 121:
                draft.cap=(draft.cap+(click==120?-1:1)+caps.Length)%caps.Length;
                break;
            case 122: case 123: draft.fps=click==123;break;
            case 130: case 131: draft.volume=Mathf.Clamp(draft.volume+(click==130?-5:5),0,100);break;
            case 150: case 151: case 152: draft.difficulty=click-150;break;
            case 140: case 141: draft.mouse=Mathf.Clamp(draft.mouse+(click==140?-1:1),2,60);break;
        }
        return false;
    }

    static void Stepper(CombatHud u,int id,float x,float y,string value,float progress=-1) {
        u.Button(id,x,y,56,"−",false);
        u.Box(x+62,y,376,52,"112234");
        u.Title(x+250,y+25,value,23,White,1);
        if(progress>=0) {
            u.Box(x+62,y+48,376,4,Line);
            u.Box(x+62,y+48,376*progress,4,Mint);
        }
        u.Button(id+1,x+444,y,56,"+",false);
    }
    public void Draw(CombatHud u) {
        float l=u.W/2-534,r=l+568,t=u.H/2-310;
        u.Box(0,0,u.W,u.H,"04101DF5");
        u.Box(l,t+3,39,39,Mint,"Mark");
        u.Title(l+52,t+21,"FRACTURED",30);
        u.Txt(l+202,t+23,"/    EINSTELLUNGEN",16,Fog);
        u.Txt(l+1068,t+23,"Esc   Zurück ohne Speichern",16,Fog,2);
        u.Box(l,t+59,1068,1,Line);
        u.Title(l,t+99,"GRAFIK",40);
        u.Title(r,t+99,"SPIELOPTIONEN",40);
        u.Box(l+534,t+85,1,431,Line);

        u.Txt(l,t+150,"ANZEIGEMODUS",15,Fog);
        u.Button(112,l,t+168,246,"FENSTER",!draft.fullscreen);
        u.Button(113,l+254,t+168,246,"VOLLBILD",draft.fullscreen);
        var size=OutputSize(draft);
        string label=draft.resolution==0?"AUTO":sizes[draft.resolution-1].x+" × "+sizes[draft.resolution-1].y;
        u.Txt(l,t+248,"AUFLÖSUNG",15,Fog);
        u.Txt(l+500,t+248,Application.isEditor?"Im Build wirksam":size.x+" × "+size.y+" px",15,Mint,2);
        Stepper(u,110,l,t+266,label);
        u.Txt(l,t+346,"QUALITÄT",15,Fog);
        for(int i=0;i<3;i++) u.Button(114+i,l+169*i,t+364,162,qualityNames[i],draft.quality==i);
        u.Txt(l,t+441,qualityNotes[draft.quality],16,Fog);
        u.Txt(l,t+486,"FPS-LIMIT",15,Fog);
        Stepper(u,120,l,t+504,caps[draft.cap]<0?"AUS":caps[draft.cap]+" FPS");

        u.Txt(r,t+150,"GESAMTLAUTSTÄRKE",15,Fog);
        Stepper(u,130,r,t+168,draft.volume+" %",draft.volume/100f);
        u.Txt(r,t+248,"MAUSEMPFINDLICHKEIT",15,Fog);
        Stepper(u,140,r,t+266,(draft.mouse*.05f).ToString("F2",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+" ×",(draft.mouse-2)/58f);
        u.Txt(r,t+346,"FPS ANZEIGEN",15,Fog);
        u.Button(122,r,t+364,246,"AUS",!draft.fps);
        u.Button(123,r+254,t+364,246,"EIN",draft.fps);
        u.Txt(r,t+436,"KI IN CORE BREAK    /    AB NÄCHSTEM MATCH",15,Fog);
        u.Button(150,r,t+448,162,"LEICHT",draft.difficulty==0);
        u.Button(151,r+169,t+448,162,"NORMAL",draft.difficulty==1);
        u.Button(152,r+338,t+448,162,"SCHWER",draft.difficulty==2);
        u.Button(102,r,t+504,500,"STANDARDWERTE LADEN",false);
        u.Box(l,t+571,1068,1,Line);
        u.Button(100,l,t+586,246,"ABBRECHEN",false);
        u.Button(101,l+790,t+586,278,"ANWENDEN",true);
    }
}
