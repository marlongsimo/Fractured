using UnityEditor;

class LyraImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/PulseGear/Textures/") &&
           !assetPath.StartsWith("Assets/Resources/PulseRig/Textures/") &&
           !assetPath.StartsWith("Assets/Resources/LyraRig/Textures/") &&
           !assetPath.StartsWith("Assets/Resources/LyraDrone/Textures/")) return;
        var map=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png")) map.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_TeamMask.png") || assetPath.EndsWith("_MetalSmooth.png")) {
            map.sRGBTexture=false;
            map.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }

    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith("Assets/Resources/LyraRig/Models/") && !assetPath.StartsWith("Assets/Resources/PulseRig/Models/")) return;
        var model=(ModelImporter)assetImporter;
        bool arms=assetPath.Contains("_FP_Arms");
        model.animationType=arms?ModelImporterAnimationType.Generic:ModelImporterAnimationType.Human;
        model.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        model.optimizeGameObjects=false;
        model.importAnimation=assetPath.EndsWith("_Motion.fbx");
        model.animationCompression=ModelImporterAnimationCompression.Off;
    }
}
