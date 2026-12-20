using System;
using System.IO;
class CheckCoreTimeline {
    static void Expect(float got,float expected) {
        if(Math.Abs(got-expected)>.001f) throw new Exception(got+" expected "+expected);
    }
    static void Main() {
        var grid=new HarborGrid(File.ReadAllText("Assets/Resources/NeoHarbor/Obstacles.txt"));
        var m=new CoreBreak(grid);
        var view=new CoreTimeline();
        Expect(view.Sample(m),-1);
        m.Start();
        m.units[0].pos=CoreBreak.Sites[1];
        m.Tick(1,true,false);
        Expect(view.Sample(m),1);
        Expect(view.Site,1);
        m.Tick(.1f,false,false);
        Expect(view.Sample(m),.6f);
        m.Tick(.2f,false,false);
        Expect(view.Sample(m),-1);
        m.units[0].pos=CoreBreak.Sites[0];
        m.Tick(2,true,false);
        Expect(view.Sample(m),2);
        Expect(view.Site,0);
        m.Tick(2.5f,false,false);
        Expect(view.Sample(m),2.5f);
        m.Sight=(a,b)=>false;
        m.units[3].pos=CoreBreak.Sites[0];
        m.Tick(.1f,false,true);
        Expect(view.Sample(m),4.1f);
        m.Tick(.1f,false,false);
        Expect(view.Sample(m),2.7f);
        for(int i=0;i<41 && m.Playing;i++) m.Tick(.1f,false,true);
        Expect(view.Sample(m),8);
        m.Tick(5,false,false);
        Expect(view.Sample(m),-1);
        m.Start();
        m.units[0].pos=CoreBreak.Sites[1];
        m.Tick(2,true,false);
        Expect(view.Sample(m),2);
        m.Tick(30,false,false);
        Expect(view.Sample(m),-1);
        Console.WriteLine("Core timeline checks passed.");
    }
}
