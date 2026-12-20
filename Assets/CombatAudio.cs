using System.Collections.Generic;
using UnityEngine;

// Scene-local 3D emitters. Pitch variation uses its own RNG so audio cannot
// change shot spread or subsequent gameplay randomness.
internal static class CombatAudio
{
    const int Voices=24;
    static readonly AudioSource[] sources=new AudioSource[Voices];
    static readonly double[] started=new double[Voices];
    static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    static readonly Dictionary<Collider,int> floors=new Dictionary<Collider,int>();
    static readonly System.Random random=new System.Random(2080);
    static readonly string[,] pairs={
        {"shot_spark_1","shot_spark_2"}, {"shot_rift_1","shot_rift_2"}, {"shot_vesper_1","shot_vesper_2"},
        {"step_tile_1","step_tile_2"}, {"step_lane_1","step_lane_2"},
        {"step_metal_1","step_metal_2"}, {"step_power_1","step_power_2"}
    };
    static readonly int[] variant=new int[pairs.GetLength(0)];
    static Transform root;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Prepare()
    {
        if(root) return;
        floors.Clear();
        clips.Clear();
        foreach(var clip in Resources.LoadAll<AudioClip>("Audio")) clips[clip.name]=clip;
        root=new GameObject("Combat audio").transform;
        for(int i=0;i<Voices;i++) {
            var s=new GameObject("Voice "+i).AddComponent<AudioSource>();
            s.transform.SetParent(root,false);
            s.playOnAwake=false;
            s.rolloffMode=AudioRolloffMode.Linear;
            s.dopplerLevel=0;
            s.minDistance=1.6f;
            sources[i]=s;
        }
    }

    // Lower Unity priority numbers win. Steal the oldest low-priority sound
    // first so rapid gunfire cannot cut off the local reload or core warning.
    static int Available(int priority)
    {
        int victim=-1;
        for(int i=0;i<Voices;i++) {
            var s=sources[i];
            if(!s.isPlaying) return i;
            if(s.priority<priority) continue;
            if(victim<0 || s.priority>sources[victim].priority ||
               (s.priority==sources[victim].priority && started[i]<started[victim])) victim=i;
        }
        return victim;
    }

    static void Play(string id,Vector3 position,float volume,bool spatial,int priority,float range,float pitch,float duration=0)
    {
        if(volume<=0) return;
        if(!root) Prepare();
        if(!clips.TryGetValue(id,out var clip) || !clip) return;
        int i=Available(priority);
        if(i<0) return;
        var source=sources[i];
        source.Stop();
        source.transform.position=position;
        source.clip=clip;
        source.priority=priority;
        source.spatialBlend=spatial?1:0;
        source.maxDistance=range;
        source.volume=Mathf.Clamp01(volume);
        source.pitch=duration>0?Mathf.Clamp(clip.length/duration,.1f,3):pitch;
        started[i]=AudioSettings.dspTime;
        source.Play();
    }

    static string Alternate(int index)
    {
        variant[index]^=1;
        return pairs[index,variant[index]];
    }

    public static void Shot(int gun,Vector3 position,bool spatial)
    {
        int index=Mathf.Clamp(gun,0,2);
        float pitch=.974f+.052f*(float)random.NextDouble();
        Play(Alternate(index),position,spatial?.38f:.73f,spatial,spatial?100:45,34,pitch);
    }

    // Neo Harbor marks its walkable modules by FBX root name. Layer 8 is
    // the local character, 9 the squads, 30 the first-person view model.
    static int Surface(Vector3 feet)
    {
        const int environment=~((1<<8)|(1<<9)|(1<<30));
        if(!Physics.Raycast(feet+Vector3.up*.35f,Vector3.down,out var hit,1.05f,
                            environment,QueryTriggerInteraction.Ignore)) return 3;
        var floor=hit.collider;
        if(floors.TryGetValue(floor,out int index)) return index;
        index=3;
        for(var t=floor.transform;t;t=t.parent) {
            var name=t.name;
            if(name.StartsWith("Floor_2")) { index=4;break; }
            if(name.StartsWith("Floor_4") || name.StartsWith("Crate_2") || name.StartsWith("Cover_3")) { index=6;break; }
            if(name.StartsWith("Floor_3") || name.StartsWith("Stair") || name.StartsWith("Container") ||
               name.StartsWith("Gantry") || name.StartsWith("Crate") || name.StartsWith("Rail")) { index=5;break; }
        }
        floors[floor]=index;
        return index;
    }

    public static void Footstep(Vector3 position,float volume)
    {
        if(volume<=0) return;
        float pitch=.94f+.12f*(float)random.NextDouble();
        // Keep quiet crouch steps local. Sprinting carries across a lane.
        float distance=volume<.2f?3.5f:volume<.55f?8:18;
        Play(Alternate(Surface(position)),position,volume,true,145,distance,pitch);
    }

    public static void Sound(string id,Vector3 at,float volume,bool spatial,float duration)
    {
        if(id=="step") { Footstep(at,volume);return; }
        int priority=!spatial || id=="warn"?30:id=="impact"?165:85;
        Play(id,at,volume,spatial,priority,32,1,duration);
    }

    public static void Stop()
    {
        if(!root) return;
        foreach(var source in sources) if(source) source.Stop();
    }
}
