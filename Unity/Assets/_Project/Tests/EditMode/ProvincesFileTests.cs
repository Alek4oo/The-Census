using System.IO;
using System.Linq;
using Census.Core.Data;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>Checks the real StreamingAssets/Data/provinces.json, so a broken edit fails a test.</summary>
    public class ProvincesFileTests
    {
        private static string ReadFile()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json");
            return File.ReadAllText(path);
        }

        [Test]
        public void ProvincesJson_LoadsWithoutErrors()
        {
            Assert.DoesNotThrow(() => ProvinceLoader.Load(ReadFile()));
        }

        [Test]
        public void ProvincesJson_Has33Provinces_AndConstantinopleIsTheCapital()
        {
            var registry = ProvinceLoader.Load(ReadFile());

            Assert.That(registry.Count, Is.EqualTo(33));
            var capital = registry.All.Single(p => p.IsCapital);
            Assert.That(capital.Key, Is.EqualTo("constantinople"));
        }

        [Test]
        public void ProvincesJson_StartsWith350000People()
        {
            Assert.That(ProvinceLoader.Load(ReadFile()).All.Sum(p => p.StartPopulation), Is.EqualTo(350000));
        }
    }
}
