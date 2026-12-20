using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using System.Linq;

// Fail on missing models and broken bone mappings before spending time exporting the player.
static class CombatBuildCheck
{
    [MenuItem("Tools/Fractured/Check Hero Combat")]
    public static void Validate()
    {
        Shader shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/TeamArmor.shader");
        if(!shader || ShaderUtil.ShaderHasError(shader))
            throw new BuildFailedException("TeamArmor.shader konnte nicht kompiliert werden.");
        foreach(HeroId hero in new[]{HeroId.Vex,HeroId.Lyra,HeroId.Pulse}) {
            var body=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/"+HeroArmor.Path(hero)+".fbx");
            if(!body) throw new BuildFailedException("Fehlendes Modell "+hero);
            var animator=body.GetComponent<Animator>();
            if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new BuildFailedException("Ungültiger Avatar "+hero);
            var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Resources/BodyMotion/{hero}_Body.controller");
            if(!controller || controller.animationClips.Length<BodyMotion.Names.Length+BodyMotion.Extra(hero).Length)
                throw new BuildFailedException("Animationsclips fehlen. Build Body Motion ausführen für "+hero);
            var copy=Object.Instantiate(body);
            Material suit=null;
            try {
                suit=HeroArmor.Bind(hero,copy,false);
                var lods=copy.GetComponent<LODGroup>().GetLODs();
                if(lods.Length!=3 || lods.Any(level=>level.renderers.Length==0) || !suit.GetTexture("_TeamMask"))
                    throw new BuildFailedException("Detailstufe oder Teammaske fehlt bei "+hero);
                foreach(var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                    if(skin.bones.Any(t=>!t || !t.IsChildOf(copy.transform)))
                        throw new BuildFailedException("Ungültige Knochenbindung "+skin.name);
                    if(hero==HeroId.Vex && !skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
                        throw new BuildFailedException("VEX TeamUV fehlt auf "+skin.name);
                }
            } finally {
                Object.DestroyImmediate(copy);
                if(suit) Object.DestroyImmediate(suit);
            }
        }
        Debug.Log("Fractured: Teamfarben, Detailstufen und Controller geprüft.");
    }
}
