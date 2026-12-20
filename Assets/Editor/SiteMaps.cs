using UnityEditor;

class SiteMaps : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Site_Plate/") &&
           !assetPath.StartsWith("Assets/Resources/Site_Sign/")) return;
        var map=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("_Normal.png")) map.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_MetalSmooth.png")) {
            map.sRGBTexture=false;
            map.alphaSource=TextureImporterAlphaSource.FromInput;
        }
        if(assetPath.Contains("/Decals/") || assetPath.Contains("/Graphics/")) {
            map.alphaIsTransparency=true;
            map.alphaSource=TextureImporterAlphaSource.FromInput;
            map.wrapMode=UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
