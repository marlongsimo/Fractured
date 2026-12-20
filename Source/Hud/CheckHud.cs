using System;
using System.IO;
using System.Collections.Generic;

// Render the same logical rectangles with a browser for visual review without Unity.
public class CheckHud : HudLayout {
    readonly HashSet<int> buttons=new HashSet<int>();
    protected override bool Target(int id,float x,float y,float w,float h) {
        if(!buttons.Add(id) || x<0 || y<0 || x+w>W || y+h>H) throw new Exception("button "+id);
        return false;
    }
    static string At(float x,float y)=>"position:absolute;left:"+x+"px;top:"+y+"px;";
    protected override void Paint(float x,float y,float w,float h,string c,string icon) {
        if(x<0 || y<0 || x+w>W+.1 || y+h>H+.1) throw new Exception("bounds "+icon);
        string style=At(x,y)+"width:"+w+"px;height:"+h+"px;background:#"+c+";";
        if(icon!=null) {
            if(!File.Exists("Assets/Resources/Hud/"+icon+".png")) throw new Exception(icon);
            if(icon.StartsWith("Gun")) style+="background:transparent url("+icon+".png) center/100% 100%;";
            else style+="mask:url("+icon+".png) center/100% 100%;";
        }
        Console.WriteLine("<div style='"+style+"'></div>");
    }
    protected override void Label(float x,float y,string value,int size,string c,int align,bool display) {
        Console.WriteLine("<span style='"+At(x,y)+"color:#"+c+";font:"+size+"px "+(display?"largeText":"baseText")+";transform:translate(-"+align*50+"%,-50%)'>"+value+"</span>");
    }
    public static void Run(WeaponProfile spark,WeaponProfile rift,WeaponProfile rifle) {
        System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        string root="./";
        var m=new CoreBreak(new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt")));
        m.Select(1);m.SelectShield(1);m.Clock=12;
        var profiles=new[]{spark,rift,rifle};
        var u=new CheckHud{Hero=HeroId.Pulse};
        Console.WriteLine("<!doctype html><meta charset=utf-8><base href='"+root+"'><style>@font-face{font-family:largeText;src:url(BarlowCondensed-Bold.ttf)}@font-face{font-family:baseText;src:url(Barlow-SemiBold.ttf)}body{margin:0;white-space:pre}section{position:relative;width:1280px;height:720px;overflow:hidden;background:center/cover url(Pulse-Grip.png)}#shop{background-image:url(NeoHarbor.png)}section:not(:target){display:none}</style><section id=shop>");
        u.Shop(m,profiles,false);
        if(u.buttons.Count!=12 || !u.buttons.Contains(13) || !u.buttons.Contains(11) || !u.buttons.Contains(12)) throw new Exception("purchase controls");
        Console.WriteLine("</section><section id=game>");
        m.Start();m.Clock=68;m.Wins=3;m.Losses=2;m.units[4].hp=0;
        var gun=new WeaponState(rift);
        for(int i=0;i<6;i++) gun.Fire(i*.2f,true,true);
        u.Score(m);
        u.Marker(569,223,0,6,false);u.Marker(1200,259,1,15,false);
        u.Vitals(200,1,16,false,false,"GEHEN",.48f,0,15);
        u.HealHint("Sensor   /   9 s");
        u.Ammo(1,gun,2);
        u.Reticle(12,0,0,false);
        Console.WriteLine("</section><section id=plant>");
        u.Score(m);u.Vitals(200,1,25,false,false,"STAND",0,0,0);u.Ammo(1,gun,2);
        u.Objective("PLATZIEREN",.68f,Lime);
        Console.WriteLine("</section>");
        Console.SetOut(TextWriter.Null);
        foreach(float width in new[]{1280f,1680f}) foreach(float height in new[]{720f,800f,960f}) {
            u.Hero=width==1280?HeroId.Lyra:HeroId.Vex;u.W=width;u.H=height;u.buttons.Clear();
            u.Shop(m,profiles,true);u.Score(m);u.Vitals(5,2,50,true,true,"SPRINT",1,5,10);
            if(u.Hero==HeroId.Lyra) u.GuardBar(25);
            u.ImpactLabel(true,true);u.ImpactLabel(true,false);u.ImpactLabel(false,true);
            u.Contact(400,350,10,1);
            u.Ammo(1,new WeaponState(rift),0);u.Objective("GEGNER / ENTSCHÄRFEN",.95f,Red);
        }
    }
}
