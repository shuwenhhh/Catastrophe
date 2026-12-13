using UnityEditor;

public sealed class CleanMenuArtworkImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(assetPath!="Assets/Resources/Menu/CatastropheMainMenuClean.png")return;
        var importer=(TextureImporter)assetImporter;
        importer.sRGBTexture=true;
        importer.mipmapEnabled=false;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=2048;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
