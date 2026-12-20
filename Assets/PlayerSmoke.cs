using UnityEngine;
using System.Collections;

public partial class Range2080
{
    // Called only by the packaging pipeline in the actual graphical player.
    IEnumerator SmokeTest()
    {
        Application.runInBackground=true;
        yield return new WaitForEndOfFrame();
        if(!front || hud==null || Application.version!=VersionLabel ||
           SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Metal ||
           !Resources.Load<Texture2D>("Hud/HeroLyra") || !Resources.Load<Texture2D>("Hud/HeroPulse") ||
           !Resources.Load<Texture2D>("Hud/HeroVex")) {
            Debug.LogError("FRACTURED_SMOKE_FAILED startup");
            Application.Quit(1);
            yield break;
        }
        OpenSettings();
        yield return new WaitForEndOfFrame();
        settings=false;
        for(int i=0;i<3;i++) {
            StartMode(i,(HeroId)i);
            yield return new WaitForEndOfFrame();
            if(front || selected!=(HeroId)i || core!=(i==0) || explore!=(i==2) ||
               (i==0 && !Buying) || gun==null) {
                Debug.LogError("FRACTURED_SMOKE_FAILED mode "+i);
                Application.Quit(1);
                yield break;
            }
            if(i==0) {
                match.Start();
                UpdateCore(1f/60);
                yield return new WaitForEndOfFrame();
                for(int id=1;id<6;id++) {
                    if(team[id].Ready && match.units[id].weapon!=null) continue;
                    Debug.LogError("FRACTURED_SMOKE_FAILED hero "+id);
                    Application.Quit(1);
                    yield break;
                }
            }
            EnterFront();
            yield return new WaitForEndOfFrame();
        }
        Debug.Log("FRACTURED_SMOKE_OK "+VersionLabel);
        Application.Quit(0);
    }
}
