using System;

// Seconds in the 30 fps Core_Device_Animated take. Negative means hidden.
public sealed class CoreTimeline
{
    public int Site {get; private set;}=-1;
    float last,plant;

    public float Sample(CoreBreak match)
    {
        float dt=Math.Max(0,match.Time-last);
        last=match.Time;
        if(match.State==CoreBreak.Phase.Live) {
            if(match.User>=0) {
                Site=match.Near(match.User);
                plant=2*match.Progress/CoreBreak.Plant;
            } else {
                // Reverse only the part actually played, even for an early cancel.
                plant=Math.Max(0,plant-dt*4);
            }
            if(plant>0) return plant;
        }
        plant=0;
        Site=match.Site;
        if(match.State==CoreBreak.Phase.Armed) {
            if(match.User>=0) return 4+4*match.Progress/CoreBreak.Defuse;
            return 2+(30-match.Clock)%2;
        }
        return match.Defused?8:-1;
    }
}
