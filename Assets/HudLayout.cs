using System;

// Logical pixels. Rendering and pointer hit testing share the same rectangles.
public abstract class HudLayout
{
    protected abstract void Paint(float x,float y,float w,float h,string tint,string icon);
    protected abstract void Label(float x,float y,string value,int size,string tint,int align,bool display);
    protected abstract bool Target(int id,float x,float y,float w,float h);
    public HeroId Hero;
    bool Lyra=>Hero==HeroId.Lyra;
    bool Pulse=>Hero==HeroId.Pulse;
    public float W=1280,H=720;
    public const string White="F6FAFF", Mint="59F4CF", Red="FF716D", Orange="FF8A43", Sky="7BCBFF", Ink="071320", Fog="AEC3D3", Panel="091624EF", Line="3B5265", Lime="DEFF65";
    public void Box(float x,float y,float w,float h,string c,string icon=null) {
        if(w>0 && h>0) Paint(x,y,w,h,c,icon);
    }
    public void Txt(float x,float y,string t,int size=16,string c=White,int align=0,bool big=false) {
        Label(x,y,t,size,c,align,big);
    }
    public void Title(float x,float y,string t,int size,string c=White,int align=0) {
        Txt(x,y,t,size,c,align,true);
    }
    static string Clock(float seconds) {
        int n=Math.Max(0,(int)Math.Ceiling(seconds));
        return (n/60)+":"+(n%60).ToString("00");
    }
    public void Brand(string sub) {
        Box(30,25,244,56,Panel);
        Box(42,34,37,37,Mint,"Mark");
        Title(92,43,"NEO HARBOR",23);
        Txt(92,65,sub,13,Fog);
    }
    public void Button(int id,float x,float y,float w,string caption,bool selected) {
        bool hot=Target(id,x,y,w,52);
        Box(x,y,w,52,hot?White:selected?Mint:"213549");
        Title(x+w/2,y+25,caption,22,selected||hot?Ink:White,1);
    }
    static readonly string[] kinds={"PISTOLE","MASCHINENPISTOLE","STURMGEWEHR"};
    static readonly string[] armor={"OHNE SCHILD","LEICHT   +25","SCHWER   +50"};
    static readonly string[] guns={"Gun0","Gun1","Gun2"};
    public void Shop(CoreBreak m,WeaponProfile[] profiles,bool denied) {
        float l=W/2-534,t=H/2-310;
        Box(0,0,W,H,"04101DF2");
        Box(l,t+3,39,39,Mint,"Mark");
        Title(l+52,t+21,"FRACTURED",30);
        Txt(l+202,t+23,"/    NEO HARBOR      /    CORE BREAK",15,Fog);
        Title(l+1068,t+19,"RUNDE  "+m.Round+"    /    "+(m.Attack?"ANGRIFF":"VERTEIDIGUNG"),22,Mint,2);
        Box(l,t+59,1068,1,Line);
        Title(l,t+106,"AUSRÜSTUNG",52);
        Button(11,l+268,t+81,90,"VEX",Hero==HeroId.Vex);
        Button(12,l+364,t+81,90,"LYRA",Lyra);
        Button(13,l+460,t+81,90,"PULSE",Pulse);
        Txt(l+565,t+96,Pulse?"E   Scanprojektil":Lyra?"E   Schutzimpuls":"E   Dash",14,Fog);
        Txt(l+565,t+119,Pulse?"Q   Sensor":Lyra?"Q   Heildrohne":"Q   Selbstheilung",14,Mint);
        Txt(l+809,t+95,"GUTHABEN",14,Fog,2);
        Title(l+809,t+122,m.Credits+" CR",29,White,2);
        Box(l+834,t+85,1,54,Line);
        Txt(l+984,t+106,"KAUFPHASE",15,Fog,2);
        Title(l+1068,t+105,Clock(m.Clock),34,m.Clock<=5?Red:Lime,2);
        for(int i=0;i<3;i++) {
            float x=l+i*362,y=t+158;
            var p=profiles[i];
            bool active=m.Gun==i,can=CoreBreak.Prices[i]+CoreBreak.ShieldPrices[m.ShieldTier]<=m.Credits;
            bool hot=Target(i+1,x,y,344,232);
            string accent=active?Mint:hot?White:Line;
            Box(x,y,344,232,accent);
            Box(x+2,y+2,340,228,active?"103537":hot?"21374A":"112234");
            Box(x,y,344,4,accent);
            Box(x+17,y+18,26,26,active?Mint:Line);
            Title(x+30,y+30,(i+1).ToString(),19,active?Ink:White,1);
            Txt(x+54,y+31,kinds[i],14,active?Mint:Fog);
            if(active) Box(x+302,y+19,24,24,Mint,"Tick");
            float width=i==0?218:266;
            Box(x+(344-width)/2,y+106-width/4,width,width/2,can?White:"94A1AD",guns[i]);
            Title(x+17,y+178,CoreBreak.Names[i],29);
            Title(x+327,y+178,i==0?"GRATIS":CoreBreak.Prices[i]+" CR",22,!can?Red:active?Mint:White,2);
            Box(x+17,y+199,310,1,Line);
            Txt(x+17,y+214,p.damage[0]+" DMG      /      "+p.rpm+" RPM      /      "+p.magazine+" SCHUSS",14,Fog);
            y=t+409;
            active=m.ShieldTier==i;
            hot=Target(i+4,x,y,344,60);
            can=CoreBreak.ShieldPrices[i]+CoreBreak.Prices[m.Gun]<=m.Credits;
            Box(x,y,344,60,active?Mint:hot?White:Line);
            Box(x+2,y+2,340,56,active?"103537":hot?"21374A":"112234");
            Box(x+17,y+17,26,26,active?Mint:Line);
            Title(x+30,y+29,(i+4).ToString(),19,active?Ink:White,1);
            Box(x+55,y+17,26,26,active?Mint:Fog,"Guard");
            Title(x+91,y+29,armor[i],20,active?Mint:White);
            Txt(x+325,y+29,CoreBreak.ShieldPrices[i]+" CR",16,can?White:Red,2);
        }
        if(m.Attack) {
            Txt(l,t+519,"TEAMZIEL",15,Fog);
            Button(7,l+95,t+493,58,"A",m.Plan==0);
            Button(8,l+161,t+493,58,"B",m.Plan==1);
        } else Title(l,t+519,"A UND B VERTEIDIGEN",23,Mint);
        Txt(l+765,t+519,denied?"Zu wenig Credits":m.Total+" CR Kosten     /     "+(m.Credits-m.Total)+" CR übrig",18,denied?Red:White,2);
        Button(9,l+789,t+493,279,"BEREIT    /    ENTER",true);
        Box(l,t+571,1068,1,Line);
        Txt(l,t+598,m.Attack?"Im Zielring stehen bleiben und G zum Platzieren halten.":"Am aktiven Kern stehen bleiben und G zum Entschärfen halten.",17);
        Txt(l+1068,t+598,"H   Wechsel      V   Ansicht      Esc   Pause",16,Fog,2);
    }
    public void Score(CoreBreak m) {
        float x=W/2;
        bool armed=m.State==CoreBreak.Phase.Armed;
        Brand("CORE BREAK    /    "+(m.Attack?"ANGRIFF":"VERTEIDIGUNG"));
        Box(x-191,22,382,56,Panel);
        for(int i=0;i<2;i++) {
            string team=i==0?Mint:Orange;
            float a=x+(i==0?-191:70);
            Box(a,22,121,3,team);
            for(int j=0;j<3;j++)
                Box(a+(i==0?10:48)+j*21,40,20,24,m.Alive(3*i+j)?team:Line,"Pip");
            Title(a+(i==0?94:25),49,(i==0?m.Wins:m.Losses).ToString(),36,White,1);
        }
        Title(x,48,m.Playing?Clock(m.Clock):"ENDE",36,armed||m.Clock<=10?Red:White,1);
        Box(x-88,78,176,27,armed?Red:Panel);
        Txt(x,91,armed?"KERN "+(m.Site==0?"A":"B")+" AKTIV":"RUNDE  "+m.Round,15,armed?Ink:Fog,1);
    }
    public void Marker(float x,float y,int index,int metres,bool armed) {
        Box(x-46,y-18,92,36,Panel);
        Box(x-46,y-18,34,36,armed?Red:Lime);
        Title(x-29,y,index==0?"A":"B",22,Ink,1);
        Txt(x+17,y,metres+" m",15,White,1);
    }
    public void Objective(string text,float fraction,string color) {
        float x=W/2-186,y=H*.685f;
        Box(x,y,372,56,Panel);
        Box(x+13,y+11,29,29,color,"Core");
        Title(x+55,y+24,text,22,color);
        if(fraction>=0) {
            Txt(x+355,y+24,(int)(100*fraction)+" %",16,White,2);
            Box(x,y+51,372,5,Line);
            Box(x,y+51,372*fraction,5,color);
        }
    }
    void Ability(float x,string icon,string key,string title,float remaining,int duration) {
        float y=H-93;
        string c=remaining>0?Fog:Mint;
        Box(x,y,145,62,Panel);
        Box(x+12,y+13,32,32,c,icon);
        Title(x+53,y+19,title,19,c);
        Txt(x+53,y+41,remaining>0?Math.Ceiling(remaining)+" s":"Bereit",15);
        Box(x+110,y+16,24,24,Line);
        Title(x+122,y+27,key,18,White,1);
        Box(x,y+59,145,3,Line);
        Box(x,y+59,145*(1-Math.Max(0,remaining)/duration),3,c);
    }
    public void Contact(float x,float y,int metres,float opacity) {
        string c=opacity>.75f?Sky:opacity>.5f?"7BCBFFAA":opacity>.25f?"7BCBFF66":"7BCBFF33";
        float half=Math.Max(16,Math.Min(64,330f/Math.Max(1,metres)));
        for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2) {
            Box(x+i*half-(i>0?10:0),y+j*half,12,2,c);
            Box(x+i*half,y+j*half-(j>0?10:0),2,12,c);
        }
        if(opacity>.5f) {
            Box(x-34,y-half-26,68,22,Panel);
            Txt(x,y-half-15,metres+" m",15,Sky,1);
        }
    }
    public void GuardBar(int guard) {
        Box(30,H-164,198,33,Panel);
        Box(41,H-158,20,20,Sky,"Guard");
        Txt(70,H-148,"IMPULS    +"+guard,15,Sky);
        Box(169,H-151,48f*guard/LyraGuard.Amount,7,Sky);
    }
    public void HealHint(string text) {
        Box(W/2-118,H-134,236,34,Panel);
        Txt(W/2,H-117,text,17,Mint,1);
    }
    public void Vitals(int hp,int tier,int shield,bool broken,bool hurt,string stance,float sound,float dash,float heal) {
        float y=H-126;
        string c=hurt||hp<=50?Red:Mint;
        Box(30,y,308,95,Panel);
        Box(30,y,4,95,c);
        Title(49,y+27,Hero.ToString().ToUpperInvariant(),Pulse?20:23,c);
        Title(111,y+26,hp.ToString(),39);
        Box(193,y+16,21,21,broken?Red:Sky,"Guard");
        Title(220,y+26,broken?"BRUCH":shield.ToString(),22,broken?Red:Sky);
        for(int i=0;i<5;i++) Box(287+7*i,y+34-4*i,4,5+4*i,sound>i*.2f?Lime:Line);
        for(int i=0;i<8;i++) {
            Box(49+34*i,y+51,31,10,Line);
            Box(49+34*i,y+51,31*Math.Min(1,Math.Max(0,hp-i*25)/25f),10,c);
        }
        if(tier>0) {
            Box(49,y+66,269,4,Line);
            Box(49,y+66,269*shield/(25f*tier),4,Sky);
        }
        Txt(49,y+81,stance,13,Fog);
        Txt(320,y+81,sound>.65f?"LAUT":sound>.2f?"HÖRBAR":"LEISE",13,Fog,2);
        Ability(W/2-149,Pulse?"Probe":Lyra?"Guard":"Boost","E",Pulse?"SCAN":Lyra?"SCHUTZ":"DASH",dash,Pulse?ReconRules.ProbeCooldown:Lyra?(int)LyraGuard.Cooldown:5);
        Ability(W/2+4,Pulse?"Sensor":"Heal","Q",Pulse?"SENSOR":Lyra?"DROHNE":"HEILUNG",heal,Pulse?ReconRules.SensorCooldown:10);
    }
    public void Ammo(int index,WeaponState gun,float now) {
        float x=W-338,y=H-126;
        var p=gun.Profile;
        bool loading=gun.ReloadEnd>0;
        string c=gun.Ammo<=p.magazine*.25f?Red:White;
        Box(x,y,308,95,Panel);
        Box(x+15,y+4,108,54,White,guns[index]);
        Title(x+223,y+31,gun.Ammo.ToString("00"),47,c,2);
        Title(x+288,y+38,"/ "+gun.Reserve.ToString("00"),25,Fog,2);
        Box(x+17,y+60,273,4,Line);
        Box(x+17,y+60,273*(loading?1-(gun.ReloadEnd-now)/p.reloadSeconds:(float)gun.Ammo/p.magazine),4,loading?Lime:c==Red?Red:Mint);
        Title(x+17,y+78,CoreBreak.Names[index],18);
        Txt(x+289,y+78,loading?"NACHLADEN":gun.Ammo+gun.Reserve==0?"LEER":gun.Label+(p.modes.Length>1?"   [B]":""),14,loading?Lime:Fog,2);
    }
    public void ImpactLabel(bool head,bool broken) {
        if(!head && !broken) return;
        float x=W/2,y=H/2+57;
        string message=head?(broken?"KOPF  /  SCHILDBRUCH":"KOPFTREFFER"):"SCHILDBRUCH";
        float width=head && broken?188:132;
        Box(x-width/2,y-14,width,28,Panel);
        Box(x-width/2,y+12,width,2,broken?Sky:Orange);
        Title(x,y,message,16,head?Orange:Sky,1);
    }
    public void Reticle(float gap,float focus,int damage,bool critical) {
        float x=W/2,y=H/2;
        if(focus<.96f) for(int i=-1;i<=1;i+=2) {
            Box(x+i*gap-5,y-2,10,4,"03101EBB");
            Box(x-2,y+i*gap-5,4,10,"03101EBB");
            Box(x+i*gap-4,y-1,8,2,White);
            Box(x-1,y+i*gap-4,2,8,White);
        }
        Box(x-2,y-2,4,4,Ink);
        Box(x-1.5f,y-1.5f,3,3,Mint);
        if(damage>0) {
            Title(x,y,"×",36,critical?Red:White,1);
            Box(x+24,y-46,52,30,Panel);
            Title(x+50,y-32,damage.ToString(),22,critical?Red:White,1);
        }
    }
}
