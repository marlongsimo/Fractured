using UnityEditor;

class SparkMaps : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Spark/")) return;
        var importer=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png")) importer.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("MetalSmooth.png")) {
            importer.sRGBTexture=false;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
        }
    }
}
