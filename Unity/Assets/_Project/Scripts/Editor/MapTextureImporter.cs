using UnityEditor;
using UnityEngine;

namespace Census.Editor
{
    /// <summary>
    /// Forces the right import settings on the map textures, so they cannot be changed by accident.
    /// Province ID maps (Art/Map/*_id.png): every pixel colour must stay exactly as in the file,
    /// because the colour is the province id. Terrain (Art/Map/*_terrain.png): a normal colour
    /// texture with mipmaps, so the relief stays smooth when zoomed out.
    /// </summary>
    public sealed class MapTextureImporter : AssetPostprocessor
    {
        private const string MapFolder = "Assets/_Project/Art/Map/";

        public static bool IsIdMap(string path) =>
            path.StartsWith(MapFolder) && path.EndsWith("_id.png");

        public static bool IsTerrain(string path) =>
            path.StartsWith(MapFolder) && path.EndsWith("_terrain.png");

        private void OnPreprocessTexture()
        {
            if (IsTerrain(assetPath))
            {
                var terrain = (TextureImporter)assetImporter;
                terrain.textureType = TextureImporterType.Default;
                terrain.sRGBTexture = true;
                terrain.mipmapEnabled = true;
                terrain.filterMode = FilterMode.Bilinear;
                terrain.wrapMode = TextureWrapMode.Clamp;
                terrain.npotScale = TextureImporterNPOTScale.None; // same size and pixel grid as the ID map
                terrain.maxTextureSize = 8192;
                terrain.textureCompression = TextureImporterCompression.Uncompressed; // 1666 is not a multiple of 4, so BC compression would not work
                terrain.alphaSource = TextureImporterAlphaSource.None;
                return;
            }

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
