using UnityEditor;

class HarborTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/NeoHarbor/Textures/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.maxTextureSize=2048;
        if(assetPath.EndsWith("_Normal.png")) importer.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png")) {
            importer.sRGBTexture=false;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }
}
