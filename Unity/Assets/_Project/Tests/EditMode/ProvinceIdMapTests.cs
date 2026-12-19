using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>Checks the real provinces_id.png against the real provinces.json.</summary>
    public class ProvinceIdMapTests
    {
        private const string MapPath = "Assets/_Project/Art/Map/provinces_id.png";

        private static ProvinceMap LoadMap()
        {
            var json = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json"));
            var provinces = ProvinceLoader.Load(json);

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
            Assert.That(texture, Is.Not.Null, $"No texture at {MapPath}");
            Assert.That(texture.isReadable, Is.True, "Read/Write must be enabled on the ID map");

            var keys = texture.GetPixels32().Select(p => ProvinceMap.ColorKey(p.r, p.g, p.b)).ToArray();
            return new ProvinceMap(texture.width, texture.height, keys, provinces);
        }

        [Test]
        public void IdMap_HasNoUnknownColours()
        {
            var unknown = LoadMap().UnknownColors();
            Assert.That(unknown, Is.Empty,
                "Colours not in provinces.json: " + string.Join(", ", unknown.Select(c => "#" + c.ToString("X6"))));
        }

        [Test]
        public void IdMap_EveryProvinceHasPixels()
        {
            var missing = LoadMap().PixelCountByProvince().Where(kv => kv.Value == 0).Select(kv => kv.Key).ToArray();
            Assert.That(missing, Is.Empty, "Provinces missing from the map: " + string.Join(", ", missing));
        }

        [Test]
        public void IdMap_NeighboursMatchProvincesJson()
        {
            var report = MapValidator.Validate(LoadMap());
            Assert.That(report.MissingNeighbors.Concat(report.ExtraNeighbors), Is.Empty,
                string.Join("\n", report.Problems()));
        }
    }
}
