using UnityEditor;
using UnityEngine;

public sealed class FracturedMotionPreview : EditorWindow
{
    Animator target;
    [MenuItem("Tools/Fractured/Body Motion Preview")]
    static void Open() => GetWindow<FracturedMotionPreview>("Body Motion");
    void OnGUI()
    {
        target=(Animator)EditorGUILayout.ObjectField("Body Animator",target,typeof(Animator),true);
        if (!Application.isPlaying || !target || !target.gameObject.scene.IsValid() || !target.runtimeAnimatorController || !target.isActiveAndEnabled) {
            EditorGUILayout.HelpBox("Enter Play Mode and select an active scene Animator with a Body controller.", MessageType.Info);
            return;
        }
        foreach(string clip in BodyMotion.Names){
            int id=Animator.StringToHash("Base Layer."+clip);
            using(new EditorGUI.DisabledScope(!target.HasState(0,id))){
                if(GUILayout.Button(clip)) target.CrossFadeInFixedTime(id,.06f,0,0f);
            }
        }
    }
}
