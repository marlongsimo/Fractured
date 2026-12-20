using UnityEditor;

class ShieldTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Shield/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.maxTextureSize=1024;
        if(assetPath.EndsWith("_Normal.png")) importer.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png") || assetPath.EndsWith("_CellMask.png")) {
            importer.sRGBTexture=false;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }
}
