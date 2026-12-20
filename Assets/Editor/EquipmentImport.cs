using UnityEditor;

class EquipmentImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Rift/Textures/") &&
           !assetPath.StartsWith("Assets/Resources/Core/Textures/")) return;
        var map=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png")) map.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png")) {
            map.sRGBTexture=false;
            map.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }

    void OnPreprocessModel()
    {
        if(assetPath!="Assets/Resources/Core/Models/Core_Device_Animated.fbx") return;
        // Keep one continuous take. CoreDeviceView samples it on the match clock.
        var model=(ModelImporter)assetImporter;
        model.animationType=ModelImporterAnimationType.Legacy;
        model.importAnimation=true;
        model.animationCompression=ModelImporterAnimationCompression.Off;
    }
}
