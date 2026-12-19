using Census.Core.Model;
using UnityEngine;

namespace Census.Game.Map
{
    /// <summary>
    /// Builds the two runtime textures the map shader (Census/MapHighlight) needs:
    /// an index texture (province id and kind per pixel) and a palette (display colour per id).
    /// Colours come from ProvinceColoring, so neighbouring provinces never share a colour.
    /// </summary>
    [RequireComponent(typeof(MapView), typeof(SpriteRenderer))]
    public sealed class MapPainter : MonoBehaviour
    {
        private static readonly int IndexTexId = Shader.PropertyToID("_IndexTex");
        private static readonly int PaletteTexId = Shader.PropertyToID("_PaletteTex");
        private static readonly int PaletteSizeId = Shader.PropertyToID("_PaletteSize");

        private const byte KindWater = 0;
        private const byte KindForeign = 1;
        private const byte KindProvince = 2;

        [Tooltip("Muted atlas colours. Neighbouring provinces always get different entries.")]
        [SerializeField] private Color[] palette =
        {
            new Color32(0xD2, 0xB8, 0x78, 0xFF), // wheat
            new Color32(0xA7, 0xBE, 0x7E, 0xFF), // sage
            new Color32(0xD4, 0x9A, 0x72, 0xFF), // terracotta
            new Color32(0x8D, 0xB5, 0xAA, 0xFF), // teal
            new Color32(0xCE, 0x9C, 0xA2, 0xFF), // rose
            new Color32(0xAF, 0xA2, 0xCC, 0xFF), // lavender
        };

        private Texture2D _index;
        private Texture2D _palette;

        private void Start()
        {
            var map = GetComponent<MapView>().Map;
            if (map == null)
            {
                enabled = false;
                return;
            }

            _index = BuildIndexTexture(map);
            _palette = BuildPaletteTexture(map.Provinces);

            // .material makes a copy for this renderer, so the material asset is never changed.
            var material = GetComponent<SpriteRenderer>().material;
            material.SetTexture(IndexTexId, _index);
            material.SetTexture(PaletteTexId, _palette);
            material.SetFloat(PaletteSizeId, _palette.width);
        }

        private void OnDestroy()
        {
            if (_index != null) Destroy(_index);
            if (_palette != null) Destroy(_palette);
        }

        private static Texture2D BuildIndexTexture(ProvinceMap map)
        {
            var pixels = new Color32[map.Width * map.Height];
            var lastKey = -1;
            var lastCell = default(Color32);
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var key = map.ColorKeyAt(x, y);
                    if (key != lastKey) // neighbouring pixels are usually the same province
                    {
                        lastKey = key;
                        lastCell = Encode(key, map.Provinces);
                    }
                    pixels[y * map.Width + x] = lastCell; // row 0 = bottom, same as the ID texture
                }
            }

            var texture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false, true)
            {
                name = "Province Index",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true); // no CPU copy needed after upload
            return texture;
        }

        private static Color32 Encode(int colorKey, ProvinceRegistry provinces)
        {
            if (colorKey == MapColors.Sea)
                return new Color32(0, 0, KindWater, 255);
            if (provinces.TryGetByColor(colorKey, out var province))
                return new Color32((byte)(province.Id & 0xFF), (byte)(province.Id >> 8), KindProvince, 255);
            return new Color32(0, 0, KindForeign, 255);
        }

        private Texture2D BuildPaletteTexture(ProvinceRegistry provinces)
        {
            var colorIndex = ProvinceColoring.Assign(provinces, palette.Length);
            var maxId = 0;
            foreach (var p in provinces.All)
                maxId = Mathf.Max(maxId, p.Id);

            var width = Mathf.NextPowerOfTwo(maxId + 1);
            var pixels = new Color32[width];
            foreach (var p in provinces.All)
                pixels[p.Id] = palette[colorIndex[p.Id]];

            // sRGB texture: the palette colours are picked by eye, like any colour in the Inspector.
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false, false)
            {
                name = "Province Palette",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
