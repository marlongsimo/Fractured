using System;
using System.Numerics;

public static class LyraHeal
{
    public const int Amount=65;
    public const float Radius=12f, Cooldown=10f;
    const int MaxHealth=200;

    // Visibility is supplied by the view. Team indices stay fixed after side changes.
    public static int Target(CoreBreak m,Func<int,bool> visible)
    {
        if(!m.Playing || !m.Alive(0)) return -1;
        int best=-1;
        float bestDistance=0;
        for(int i=1;i<=2;i++) {
            var ally=m.units[i];
            if(!m.Alive(i) || ally.hp>=MaxHealth) continue;
            float distance=Vector2.DistanceSquared(m.units[0].pos,ally.pos);
            if(distance>Radius*Radius || visible==null || !visible(i)) continue;
            if(best<0 || ally.hp<m.units[best].hp ||
                (ally.hp==m.units[best].hp && distance<bestDistance)) {
                best=i;
                bestDistance=distance;
            }
        }
        if(best>=0) return best;
        return m.units[0].hp<MaxHealth?0:-1;
    }

    public static int Apply(CoreBreak m,int id)
    {
        if(!m.Playing || !m.Alive(0) || id<0 || id>2 || !m.Alive(id)) return 0;
        var target=m.units[id];
        if(target.hp>=MaxHealth || Vector2.DistanceSquared(m.units[0].pos,target.pos)>Radius*Radius) return 0;
        int gain=Math.Min(Amount,MaxHealth-target.hp);
        target.hp+=gain;
        return gain;
    }
}
