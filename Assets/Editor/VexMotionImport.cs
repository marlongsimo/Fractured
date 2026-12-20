using UnityEditor;

class VexMotionImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Vex_FP/Textures/")) return;
        var map=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png")) map.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png")) {
            map.sRGBTexture=false;
            map.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }

    void OnPreprocessModel()
    {
        if(!assetPath.EndsWith("/Vex_FP_Arms_Motion.fbx")) return;
        var model=(ModelImporter)assetImporter;
        model.animationType=ModelImporterAnimationType.Generic;
        model.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        model.optimizeGameObjects=false;
        model.importAnimation=true;
        model.animationCompression=ModelImporterAnimationCompression.Off;
    }
}
