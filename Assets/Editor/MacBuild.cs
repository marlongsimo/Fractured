using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Batch mode: -buildTarget StandaloneOSX -executeMethod MacBuild.Build -quit
public static class MacBuild
{
    const BuildTarget Target=BuildTarget.StandaloneOSX;
    const string Startup="Assets/FracturedStartup.unity";
    const string Icon="Assets/Resources/Hud/AppIcon.png";
    const string Output="Builds/macOS/Fractured.app";

    // Unity Build Automation calls this hook before its own player export.
    public static void ConfigureCloud()
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,Target))
            throw new BuildFailedException("Das Unity-Modul für macOS Build Support (Mono) fehlt.");

        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
        if(!icon || icon.width!=icon.height)
            throw new BuildFailedException("Quadratisches App-Icon fehlt unter "+Icon);

        var standalone=NamedBuildTarget.Standalone;
        string id=Environment.GetEnvironmentVariable("FRACTURED_BUNDLE_ID");
        PlayerSettings.productName="Fractured";
        PlayerSettings.bundleVersion="0.12.0";
        PlayerSettings.SetApplicationIdentifier(standalone,
            string.IsNullOrWhiteSpace(id)?"com.marlongsimo.fractured":id.Trim());
        PlayerSettings.SetScriptingBackend(standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.defaultScreenWidth=1920;
        PlayerSettings.defaultScreenHeight=1080;
        PlayerSettings.SetUseDefaultGraphicsAPIs(Target,false);
        PlayerSettings.SetGraphicsAPIs(Target,new[]{GraphicsDeviceType.Metal});
        EditorUserBuildSettings.standaloneBuildSubtarget=StandaloneBuildSubtarget.Player;
        EditorUserBuildSettings.SetPlatformSettings(BuildPipeline.GetBuildTargetName(Target),
            "Architecture",OSArchitecture.ARM64.ToString().ToLowerInvariant());

        // Supply all standalone icon sizes. Also set Unity's fallback icon.
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
        int slots=PlayerSettings.GetIconSizes(standalone,IconKind.Any).Length;
        if(slots>0) PlayerSettings.SetIcons(standalone,Enumerable.Repeat(icon,slots).ToArray(),IconKind.Any);
        FracturedMotionSetup.Build();
        CombatBuildCheck.Validate();
        EnsureStartup();
        IncludeRuntimeShaders();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Fractured/Build macOS (Apple Silicon)")]
    public static void Build()
    {
        ConfigureCloud();
        Directory.CreateDirectory("Builds/macOS");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{Startup},
            locationPathName=Output,
            targetGroup=BuildTargetGroup.Standalone,
            target=Target,
            subtarget=(int)StandaloneBuildSubtarget.Player,
            options=BuildOptions.StrictMode
        });
        if(report==null || report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("macOS-Build fehlgeschlagen. Details stehen im Unity-Log.");
        VerifyPlayer(Path.Combine(Output,"Contents","MacOS","Fractured"));
        Debug.Log("Fractured 0.12.0 für Apple Silicon erstellt. "+Path.GetFullPath(Output));
    }

    static void EnsureStartup()
    {
        // Range2080.Boot creates the scene contents after load. Preserve open user scenes.
        if(!File.Exists(Startup)) {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try {
                if(!EditorSceneManager.SaveScene(scene,Startup))
                    throw new BuildFailedException("Startszene konnte nicht gespeichert werden.");
            } finally {
                EditorSceneManager.CloseScene(scene,true);
            }
        }
        var previous=EditorBuildSettings.scenes.Where(s=>s.path!=Startup);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Startup,true)}.Concat(previous).ToArray();
    }

    static void IncludeRuntimeShaders()
    {
        // Materials are built at runtime via Shader.Find, with no scene references.
        using(var settings=new SerializedObject(GraphicsSettings.GetGraphicsSettings())) {
            var list=settings.FindProperty("m_AlwaysIncludedShaders");
            if(list==null || !list.isArray)
                throw new BuildFailedException("Unity-Shaderliste nicht gefunden.");
            foreach(var name in new[]{"Standard","Unlit/Color"}) {
                var shader=Shader.Find(name);
                if(!shader) throw new BuildFailedException("Shader fehlt. "+name);
                int i=0;
                while(i<list.arraySize && list.GetArrayElementAtIndex(i).objectReferenceValue!=shader) i++;
                if(i<list.arraySize) continue;
                list.arraySize=i+1;
                list.GetArrayElementAtIndex(i).objectReferenceValue=shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void VerifyPlayer(string executable)
    {
        // Reject accidental Intel and universal builds. Thin ARM64 Mach-O, little endian.
        using(var reader=new BinaryReader(File.OpenRead(executable))) {
            if(reader.ReadUInt32()!=0xfeedfacf || reader.ReadUInt32()!=0x0100000c)
                throw new BuildFailedException("Der erzeugte macOS-Player ist kein reines ARM64-Binary.");
        }
    }
}
