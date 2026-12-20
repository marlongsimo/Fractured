using System;
using System.Numerics;

public static class LyraGuard
{
    public const int Amount=25;
    public const float Duration=5f, Radius=8f, Cooldown=16f;

    public static int Cast(CoreBreak m,Func<int,bool> visible)
    {
        if(!m.Playing || !m.Alive(0)) return 0;
        int count=0;
        for(int i=0;i<3;i++) {
            if(!m.Alive(i)) continue;
            var target=m.units[i];
            if(i!=0 && (Vector2.DistanceSquared(m.units[0].pos,target.pos)>Radius*Radius
                        || visible==null || !visible(i))) continue;
            target.guard=Amount;
            target.guardUntil=m.Time+Duration;
            count++;
        }
        return count;
    }

    public static int Points(CoreBreak m,int id)
    {
        return m.Playing && m.Alive(id)?m.units[id].GuardAt(m.Time):0;
    }
}
