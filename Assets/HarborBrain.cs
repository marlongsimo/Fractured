using System;
using System.Collections.Generic;
using System.Globalization;
using V=System.Numerics.Vector2;

public sealed class HarborGrid
{
    const int W=77,H=61;
    readonly bool[] blocked=new bool[W*H], tall=new bool[W*H];
    readonly int[] queue=new int[W*H],parent=new int[W*H];
    static readonly int[] offsets={1,-1,W,-W,W+1,W-1,-W+1,-W-1};
    static V Point(int i)=>new V((i%W-38)*.5f,(i/W-30)*.5f);
    static int Cell(V p)=>(int)Math.Round(2*p.X)+38+W*((int)Math.Round(2*p.Y)+30);
    public HarborGrid(string data)
    {
        foreach(string row in data.Split('\n')) {
            if(string.IsNullOrWhiteSpace(row)) continue;
            var a=Array.ConvertAll(row.Trim().Split(' '),x=>float.Parse(x,CultureInfo.InvariantCulture));
            for(int i=0;i<blocked.Length;i++) {
                V p=Point(i);
                float gap=Math.Max(Math.Max(a[0]-p.X,p.X-a[2]),Math.Max(a[1]-p.Y,p.Y-a[3]));
                if(gap<.68f) blocked[i]=true;
                if(gap<=.24f && a[4]>=1.35f) tall[i]=true;
            }
        }
    }

    public bool Free(V p)=>Math.Abs(p.X)<=19 && Math.Abs(p.Y)<=15 && !blocked[Cell(p)];
    public bool Hidden(V a,V b)
    {
        int n=(int)(V.Distance(a,b)*5)+1;
        for(int i=1;i<n;i++) {
            V p=V.Lerp(a,b,(float)i/n);
            if(Math.Abs(p.X)<=19 && Math.Abs(p.Y)<=15 && tall[Cell(p)]) return true;
        }
        return false;
    }

    // Breadth-first search. Pick the closest reachable point when a goal is obstructed.
    public void Route(V start,V goal,bool cover,Queue<V> path)
    {
        path.Clear();
        int root=Cell(start),best=root,head=0,count=1;
        Array.Clear(parent,0,parent.Length);
        queue[0]=root;
        parent[root]=-1;
        float cost=float.MaxValue;
        while(head<count) {
            int i=queue[head++];
            V p=Point(i);
            float d=V.DistanceSquared(p,goal);
            if(cover) {
                if(d>4 && Hidden(p,goal)) {best=i;break;}
            } else if(d<cost) {
                best=i;cost=d;
                if(d<.063f) break;
            }
            foreach(int delta in offsets) {
                int j=i+delta;
                if(j<0 || j>=parent.Length || parent[j]!=0 || blocked[j]) continue;
                int dx=j%W-i%W;
                if(Math.Abs(dx)>1) continue;
                if(dx!=0 && Math.Abs(delta)>1 && (blocked[i+dx]||blocked[j-dx])) continue;
                parent[j]=i+1;
                queue[count++]=j;
            }
        }
        int len=0;
        for(int j=best;j!=root;j=parent[j]-1) queue[len++]=j;
        while(len>0) path.Enqueue(Point(queue[--len]));
    }
}

public sealed class HarborBrain
{
    public enum Mode { Guard, Investigate, Pursue, Flank, Cover, Hold, Return }
    public Mode State {get;private set;}
    public V Position {get;private set;}
    public V Last {get;private set;}
    public bool Alert(float t)=>t<memory;
    readonly int side;
    readonly V home;
    readonly HarborGrid map;
    readonly Queue<V> path=new Queue<V>();
    float memory,hide,flank,replan,cooldown;
    V flankGoal;
    public HarborBrain(HarborGrid grid,int index)
    {
        map=grid;side=index-1;
        home=new V(side*5,side==0?1.5f:.5f);
        Reset();
    }
    public void Reset()
    {
        Position=home;Last=home;
        State=Mode.Guard;
        memory=hide=flank=replan=cooldown=0;
        path.Clear();
    }
    public void Hear(float t,V source,float radius)
    {
        if(V.Distance(Position,source)>radius*(map.Hidden(Position,source)?.58f:1f)) return;
        Last=source;
        memory=t+4;
    }
    public void Hurt(float t,V source)
    {
        Last=source;memory=t+5;
        if(t<cooldown) return;
        hide=t+3.6f;cooldown=t+6;flank=0;
        map.Route(Position,Last,true,path);
        if(path.Count==0 && !map.Hidden(Position,Last)) hide=0;
        State=Mode.Cover;
    }
    public void Step(float t,float dt,V player,bool visible,float speedScale,bool locked)
    {
        if(visible) { Last=player; memory=t+4; }
        if(locked) return;
        float dist=V.Distance(Position,Last);
        if(t<hide && path.Count==0 && !map.Hidden(Position,Last)) hide=0;
        if(t>=hide) {
            if(side!=0 && visible && t>=cooldown && dist>5) {
                var toward=V.Normalize(Last-Position);
                flankGoal=Last+new V(-toward.Y,toward.X)*side*5-toward*2;
                flank=t+2.6f;
                cooldown=t+6;
            }
            bool circling=t<flank && V.Distance(Position,flankGoal)>1;
            if(!circling) flank=0;
            Mode next=!Alert(t)?(V.Distance(Position,home)<.4f?Mode.Guard:Mode.Return)
                :circling?Mode.Flank:!visible?Mode.Investigate:dist>4.5f?Mode.Pursue:Mode.Hold;
            if(next!=State || t>=replan) {
                path.Clear();
                if(next!=Mode.Guard && next!=Mode.Hold)
                    map.Route(Position,next==Mode.Return?home:circling?flankGoal:Last,false,path);
                replan=t+.35f;
            }
            State=next;
        }
        float travel=dt*speedScale*(State==Mode.Cover?4.6f:State==Mode.Flank?4.2f:3.2f);
        while(travel>0 && path.Count>0) {
            V delta=path.Peek()-Position;
            float d=delta.Length();
            if(d<=travel) {Position=path.Dequeue();travel-=d;}
            else {Position+=delta*(travel/d);break;}
        }
    }
}
