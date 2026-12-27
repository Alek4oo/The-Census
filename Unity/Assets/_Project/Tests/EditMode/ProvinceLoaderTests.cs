using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ProvinceLoaderTests
    {
        // Two valid neighbouring provinces. Tests change one thing in it to break it.
        private const string ValidJson = @"{
          ""version"": 1,
          ""provinces"": [
            { ""id"": 1, ""key"": ""constantinople"", ""name"": ""Constantinople"", ""color"": ""#BF5656"",
              ""resource"": ""Fish"", ""population"": 40000, ""stationLevel"": 3, ""isCapital"": true, ""neighbors"": [2] },
            { ""id"": 2, ""key"": ""edirne"", ""name"": ""Edirne"", ""color"": ""#3D72F2"",
              ""resource"": ""Grain"", ""population"": 16000, ""stationLevel"": 2, ""isCapital"": false, ""neighbors"": [1] }
          ]
        }";

        private static DataValidationException LoadInvalid(string json)
        {
            return Assert.Throws<DataValidationException>(() => ProvinceLoader.Load(json));
        }

        [Test]
        public void Load_ValidJson_ReadsAllProvinces()
        {
            var registry = ProvinceLoader.Load(ValidJson);

            Assert.That(registry.Count, Is.EqualTo(2));
            var edirne = registry.GetById(2);
            Assert.That(edirne.Name, Is.EqualTo("Edirne"));
            Assert.That(edirne.ColorKey, Is.EqualTo(0x3D72F2));
            Assert.That(edirne.Resource, Is.EqualTo(ResourceType.Grain));
            Assert.That(edirne.NeighborIds, Is.EqualTo(new[] { 1 }));
            Assert.That(edirne.StartPopulation, Is.EqualTo(16000));
            Assert.That(edirne.StartStationLevel, Is.EqualTo(2));
        }

        [Test]
        public void TryGetByColor_KnownColour_FindsProvince()
        {
            var registry = ProvinceLoader.Load(ValidJson);

            Assert.That(registry.TryGetByColor(0xBF5656, out var province), Is.True);
            Assert.That(province.Id, Is.EqualTo(1));
        }

        [TestCase(MapColors.Sea)]
        [TestCase(MapColors.Foreign)]
        [TestCase(0x123456)]
        public void TryGetByColor_UnknownColour_ReturnsFalse(int color)
        {
            var registry = ProvinceLoader.Load(ValidJson);

            Assert.That(registry.TryGetByColor(color, out _), Is.False);
        }

        [Test]
        public void Load_DuplicateId_Throws()
        {
            var json = ValidJson.Replace(@"""id"": 2", @"""id"": 1").Replace(@"""neighbors"": [1]", @"""neighbors"": []");
            var ex = LoadInvalid(json);
            Assert.That(ex.Errors.Any(e => e.Contains("Duplicate id 1")), Is.True, ex.Message);
        }

        [Test]
        public void Load_DuplicateColour_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace("#3D72F2", "#BF5656"));
            Assert.That(ex.Errors.Any(e => e.Contains("Duplicate colour #BF5656")), Is.True, ex.Message);
        }

        [TestCase("#000000")]
        [TestCase("#808080")]
        public void Load_ReservedColour_Throws(string color)
        {
            var ex = LoadInvalid(ValidJson.Replace("#3D72F2", color));
            Assert.That(ex.Errors.Any(e => e.Contains("reserved")), Is.True, ex.Message);
        }

        [Test]
        public void Load_BadColour_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace("#3D72F2", "blue"));
            Assert.That(ex.Errors.Any(e => e.Contains("'blue'")), Is.True, ex.Message);
        }

        [Test]
        public void Load_UnknownResource_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace(@"""Grain""", @"""Silk"""));
            Assert.That(ex.Errors.Any(e => e.Contains("'Silk'")), Is.True, ex.Message);
        }

        [Test]
        public void Load_MissingNeighbour_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace(@"""neighbors"": [2]", @"""neighbors"": [2, 7]"));
            Assert.That(ex.Errors.Any(e => e.Contains("neighbour 7 does not exist")), Is.True, ex.Message);
        }

        [Test]
        public void Load_OneWayNeighbour_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace(@"""neighbors"": [1]", @"""neighbors"": []"));
            Assert.That(ex.Errors.Any(e => e.Contains("does not list 1")), Is.True, ex.Message);
        }

        [Test]
        public void Load_NoCapital_Throws()
        {
            var ex = LoadInvalid(ValidJson.Replace(@"""isCapital"": true", @"""isCapital"": false"));
            Assert.That(ex.Errors.Any(e => e.Contains("exactly one capital")), Is.True, ex.Message);
        }

        [TestCase(@"""population"": 16000, ", "", "population is missing")]
        [TestCase(@"""population"": 16000", @"""population"": 0", "Population must be positive")]
        [TestCase(@"""stationLevel"": 2, ", "", "stationLevel is missing")]
        [TestCase(@"""stationLevel"": 2", @"""stationLevel"": 6", "Station level must be from 1 to 5")]
        public void Load_BadStartValue_Throws(string valid, string broken, string expectedError)
        {
            var ex = LoadInvalid(ValidJson.Replace(valid, broken));
            // A province that cannot be read also gives errors in its neighbours.
            Assert.That(ex.Errors.Any(e => e.Contains(expectedError)), Is.True, ex.Message);
        }

        [Test]
        public void Load_EmptyName_Throws()
        {
            LoadInvalid(ValidJson.Replace(@"""Edirne""", @""""""));
        }

        [Test]
        public void Load_SeveralProblems_ReportsAllOfThem()
        {
            var json = ValidJson.Replace("#3D72F2", "blue").Replace(@"""Fish""", @"""Silk""");
            var ex = LoadInvalid(json);
            Assert.That(ex.Errors.Count, Is.GreaterThanOrEqualTo(2), ex.Message);
        }

        [TestCase("")]
        [TestCase("{ not json")]
        [TestCase(@"{ ""version"": 1, ""provinces"": [] }")]
        public void Load_EmptyOrBrokenJson_Throws(string json)
        {
            LoadInvalid(json);
        }
    }
}
