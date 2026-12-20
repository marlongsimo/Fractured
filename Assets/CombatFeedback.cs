using UnityEngine;
using static HudLayout;

public partial class Range2080
{
    // Keep the direction at impact in world space. Turning the camera rotates the warning.
    readonly Vector3[] attackDirection=new Vector3[6];
    readonly float[] attackUntil=new float[6];
    readonly float[] botTravel=new float[6];
    float headUntil,crackUntil;

    void ResetFeedback()
    {
        headUntil=crackUntil=0;
        System.Array.Clear(attackUntil,0,attackUntil.Length);
        System.Array.Clear(botTravel,0,botTravel.Length);
    }

    void Incoming(int source,Vector3 position)
    {
        attackDirection[source]=Vector3.ProjectOnPlane(position-transform.position,Vector3.up);
        attackUntil[source]=elapsed+.68f;
        hurt=elapsed+.3f;
    }

    void DrawFeedback(CombatHud u)
    {
        for(int i=0;i<attackUntil.Length;i++) {
            float left=attackUntil[i]-elapsed;
            if(left<=0) continue;
            float angle=Vector3.SignedAngle(transform.forward,attackDirection[i],Vector3.up);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(angle,new Vector2(Screen.width*.5f,Screen.height*.5f));
            float x=u.W*.5f,y=u.H*.5f-102;
            string color=left>.32f?Orange:left>.14f?"FF8A4399":"FF8A4344";
            for(int j=-4;j<=4;j++)
                u.Box(x+j*7-3,y+j*j*.27f,7,6-Mathf.Abs(j),color);
            GUI.matrix=matrix;
        }
        u.ImpactLabel(headUntil>elapsed,crackUntil>elapsed);
    }

    void BotSteps(int i,float dt)
    {
        var a=match.units[i];
        if(!match.Playing || a.hp<=0 || a.dashUntil>match.Time) return;
        botTravel[i]+=a.velocity.Length()*dt;
        bool quiet=a.cover>match.Time;
        if(botTravel[i]<(quiet?1.03f:1.55f)) return;
        botTravel[i]=0;
        RangeFX.Footstep(World(a.pos),quiet?.13f:.42f);
    }
}
