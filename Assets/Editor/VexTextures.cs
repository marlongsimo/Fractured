using UnityEditor;

class VexTextures : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(!assetPath.StartsWith("Assets/Resources/Vex/Vex_LOD")) return;
        var model=(ModelImporter)assetImporter;
        model.generateSecondaryUV=false;
        model.optimizeGameObjects=false;
        model.importAnimation=false;
        model.animationType=ModelImporterAnimationType.Human;
        model.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
    }

    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Vex/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.maxTextureSize=2048;
        if(assetPath.EndsWith("_TeamMask.png")) {
            importer.sRGBTexture=false;
            importer.wrapMode=UnityEngine.TextureWrapMode.Clamp;
        }
        if(assetPath.EndsWith("_Normal.png")) importer.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png")) {
            importer.sRGBTexture=false;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }
}
