using UnityEditor;

// Zorgt dat alle PNG's in Assets/Resources/Art automatisch goed worden ingesteld:
// - als Sprite (anders kan Resources.Load<Sprite> ze niet vinden)
// - precies 1 unit BREED in de wereld (pixels-per-unit = breedte van het plaatje).
//   Zo is schalen makkelijk: localScale 2 = 2 units breed, voor elk plaatje.
// De PNG's komen uit art/tools/export-png.js.
public class ArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Art/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width > 0) importer.spritePixelsPerUnit = width;
        importer.maxTextureSize = 2048;
    }
}
