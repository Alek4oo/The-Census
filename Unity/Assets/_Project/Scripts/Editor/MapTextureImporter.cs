using UnityEditor;
using UnityEngine;

namespace Census.Editor
{
    /// <summary>
    /// Forces the right import settings on province ID maps (Art/Map/*_id.png), so they cannot be
    /// changed by accident. Every pixel colour must stay exactly as in the file, because the
    /// colour is the province id.
    /// </summary>
    public sealed class MapTextureImporter : AssetPostprocessor
    {
        private const string MapFolder = "Assets/_Project/Art/Map/";

        public static bool IsIdMap(string path) =>
            path.StartsWith(MapFolder) && path.EndsWith("_id.png");

        private void OnPreprocessTexture()
        {
            if (!IsIdMap(assetPath))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;          // no blending between neighbouring colours
            importer.mipmapEnabled = false;                   // mipmaps would average colours
            importer.textureCompression = TextureImporterCompression.Uncompressed; // compression changes colours
            importer.maxTextureSize = 8192;                   // never scale the map down
            importer.isReadable = true;                       // needed for GetPixels32 (click lookup)
            importer.sRGBTexture = false;                     // shader sees the same values as the file
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
