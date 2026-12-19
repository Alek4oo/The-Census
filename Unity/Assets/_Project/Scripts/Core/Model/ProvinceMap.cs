using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Model
{
    /// <summary>
    /// CPU copy of the province ID map: one 0xRRGGBB colour per pixel.
    /// Finding the province under a pixel is one array read plus one dictionary lookup (O(1)).
    /// Row 0 is the BOTTOM row, the same order as Unity's Texture2D.GetPixels32().
    /// </summary>
    public sealed class ProvinceMap
    {
        private readonly int[] _colors;
        private readonly ProvinceRegistry _provinces;

        public int Width { get; }
        public int Height { get; }

        /// <summary>The provinces this map was built with.</summary>
        public ProvinceRegistry Provinces => _provinces;

        public ProvinceMap(int width, int height, int[] colorKeys, ProvinceRegistry provinces)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("Map size must be positive.");
            if (colorKeys == null)
                throw new ArgumentNullException(nameof(colorKeys));
            if (colorKeys.Length != width * height)
                throw new ArgumentException($"Expected {width * height} pixels, got {colorKeys.Length}.", nameof(colorKeys));

            Width = width;
            Height = height;
            _colors = colorKeys;
            _provinces = provinces ?? throw new ArgumentNullException(nameof(provinces));
        }

        /// <summary>Packs one pixel's colour the same way as Province.ColorKey.</summary>
        public static int ColorKey(byte r, byte g, byte b) => (r << 16) | (g << 8) | b;

        /// <summary>The raw 0xRRGGBB colour at pixel (x, y). Throws outside the map.</summary>
        public int ColorKeyAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                throw new ArgumentOutOfRangeException(nameof(x), $"Pixel ({x}, {y}) is outside the {Width}x{Height} map.");
            return _colors[y * Width + x];
        }

        /// <summary>The province at pixel (x, y), or null for sea, foreign land or outside the map.</summary>
        public Province ProvinceAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return null;
            return _provinces.TryGetByColor(_colors[y * Width + x], out var province) ? province : null;
        }

        /// <summary>
        /// Colours on the map that are neither a province nor reserved (sea, foreign).
        /// Should be empty; anything here is a painting mistake such as anti-aliased edges.
        /// </summary>
        public IReadOnlyList<int> UnknownColors()
        {
            return _colors.Distinct()
                .Where(c => !MapColors.IsReserved(c) && !_provinces.TryGetByColor(c, out _))
                .OrderBy(c => c)
                .ToArray();
        }

        /// <summary>Number of pixels each province covers. A province with 0 pixels cannot be clicked.</summary>
        public IReadOnlyDictionary<int, int> PixelCountByProvince()
        {
            var counts = _provinces.All.ToDictionary(p => p.Id, p => 0);
            foreach (var c in _colors)
                if (_provinces.TryGetByColor(c, out var p))
                    counts[p.Id]++;
            return counts;
        }
    }
}
