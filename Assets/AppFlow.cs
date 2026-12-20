using UnityEngine;

public partial class Range2080
{
    const string VersionLabel="0.12.0";
    readonly GameOptions options=new GameOptions();
    bool front,settings;
    float frameSeconds;
    string launchError;

    void EnterFront()
    {
        RangeFX.StopAudio();
        RangeFX.Advance(float.MaxValue);
        front=true;
        settings=paused=ended=false;
        frontHero=selected;
        launchError=null;
        if(hud!=null) hud.click=0;
        Pointer(true);
        weapon.Show(false);
        arena.SetActive(false);
        squad.Reset(false);
        ResetDrone();
        ResetRecon();
    }

    void StartMode(int mode,HeroId hero)
    {
        core=true; // Let the new mode spawn once after hero selection.
        ChooseHero(hero);
        if(selected!=hero) {
            launchError="Held konnte nicht geladen werden. Bitte Assets prüfen.";
            return;
        }
        front=false;
        core=mode==0;
        explore=mode==2;
        if(core) NewMatch();
        else ResetRound();
    }

    void OpenSettings()
    {
        options.Begin();
        settings=true;
    }

    static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    bool HandleMenu()
    {
        frameSeconds=Mathf.Lerp(frameSeconds,Time.unscaledDeltaTime,frameSeconds>0?.08f:1f);
        int click=hud==null?0:hud.click;
        bool escape=Input.GetKeyDown(KeyCode.Escape);
        if(settings) {
            if(hud!=null) hud.click=0;
            if(escape || options.Handle(click)) settings=false;
            return true;
        }
        if(front) { UpdateFront();return true; }
        if(weapon.vex.Showing) return false;
        if(ended) {
            Pointer(true);
            if(hud!=null) hud.click=0;
            if(escape || click==21) EnterFront();
            else if(click==10 || Input.GetKeyDown(KeyCode.T)) ResetRound();
            else if(Input.GetKeyDown(KeyCode.F)) StartMode(2,selected);
            else if(click==22) QuitGame();
            return true;
        }
        if(escape || paused) {
            if(hud!=null) hud.click=0;
            if(escape || click==10) {
                paused=!paused;
                Pointer(paused || Buying);
            } else if(click==20) OpenSettings();
            else if(click==21) EnterFront();
            else if(click==22) QuitGame();
            return true;
        }
        return false;
    }
}
