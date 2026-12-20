using System;

// All times are measured on the paused round clock.
public static class ReconRules
{
    public const float Deploy=.8f, Lifetime=12, SensorRadius=7, ProbeRadius=10;
    public const int SensorCooldown=18, ProbeCooldown=14;
    public const float SensorMark=1.5f,ProbeMark=3, Speed=30,Range=32;
    public static bool Detect(bool probe,float age,float distance,float speed,bool sight)
    {
        if(!sight || distance<0) return false;
        if(probe) return distance<=ProbeRadius;
        return age>=Deploy && age<Lifetime && speed>=.35f && distance<=SensorRadius;
    }
    public static float Mark(float now,float previous,bool probe)=>
        Math.Max(previous,now+(probe?ProbeMark:SensorMark));
}
