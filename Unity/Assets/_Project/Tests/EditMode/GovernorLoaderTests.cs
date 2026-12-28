using System.IO;
using System.Linq;
using Census.Core.Data;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    public class GovernorLoaderTests
    {
        [Test]
        public void Load_ValidJson_ReadsAllNumbers()
        {
            var governors = GovernorLoader.Load(TestGovernors.Json.Replace(@"""honestFrom"": 0", @"""honestFrom"": 80")
                .Replace(@"PerMille"": 0", @"PerMille"": 100"), TestGovernors.MaxProvinces);

            Assert.That(governors.Names, Is.EqualTo(new[] { "Ahmed", "Bekir", "Davud", "Emin", "Halil", "Osman" }));
            Assert.That(governors.StartLoyaltyMin, Is.EqualTo(30));
            Assert.That(governors.StartLoyaltyMax, Is.EqualTo(90));
            Assert.That(governors.HonestFrom, Is.EqualTo(80));
            Assert.That(governors.DisloyalBelow, Is.EqualTo(50));
            Assert.That(governors.HiddenPerMillePerGreed, Is.EqualTo(3));
            Assert.That(governors.MaxHiddenPerMille, Is.EqualTo(400));
            Assert.That(governors.PopulationStepPerMille, Is.EqualTo(10));
            Assert.That(governors.OutputStepPerMille, Is.EqualTo(50));
            Assert.That(governors.CourierDaysPerBorder, Is.EqualTo(10));
            Assert.That(governors.StartPopulationSpreadPerMille, Is.EqualTo(100));
        }

        [TestCase(@"""min"": 30, ", "", "startLoyalty.min: missing")]
        [TestCase(@"""min"": 30", @"""min"": 91", "startLoyalty: min 91 is more than max 90")]
        [TestCase(@"""max"": 90", @"""max"": 101", "startLoyalty.max: 101 is not from 0 to 100")]
        [TestCase(@"""honestFrom"": 0,", "", "honestFrom: missing")]
        [TestCase(@"""honestFrom"": 0", @"""honestFrom"": 101", "honestFrom: 101 is not from 0 to 100")]
        [TestCase(@"""disloyalBelow"": 50", @"""disloyalBelow"": -1", "disloyalBelow: -1 is not from 0 to 100")]
        [TestCase(@"""hiddenPerMillePerGreed"": 3,", "", "hiddenPerMillePerGreed: missing")]
        [TestCase(@"""maxHiddenPerMille"": 400", @"""maxHiddenPerMille"": 1001",
            "maxHiddenPerMille: 1001 is not from 0 to 1000")]
        [TestCase(@"""populationStepPerMille"": 10", @"""populationStepPerMille"": null",
            "populationStepPerMille: missing")]
        [TestCase(@"""outputStepPerMille"": 50,", "", "outputStepPerMille: missing")]
        [TestCase(@"""courierDaysPerBorder"": 10", @"""courierDaysPerBorder"": -10",
            "courierDaysPerBorder: -10 is not from 0 to 365")]
        [TestCase(@"""startPopulationSpreadPerMille"": 0", @"""startPopulationSpreadPerMille"": 0.1", "Invalid JSON")]
        [TestCase(@"""Bekir""", @"""Ahmed""", "names: 'Ahmed' is there 2 times")]
        [TestCase(@"""Bekir""", @""" """, "names[1]: empty")]
        [TestCase(@", ""Osman""", "", "names: 5 names are not enough for 6 provinces")]
        public void Load_OneMistake_ReportsIt(string valid, string broken, string expectedError)
        {
            Assert.That(TestGovernors.Json, Does.Contain(valid), "The test must really change something");
            var json = TestGovernors.Json.Replace(valid, broken);

            var errors = Assert.Throws<DataValidationException>(
                () => GovernorLoader.Load(json, TestGovernors.MaxProvinces)).Errors;

            Assert.That(errors.Single(), Does.Contain(expectedError));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("{ not json")]
        [TestCase("{}")]
        public void Load_EmptyOrBrokenJson_Throws(string json)
        {
            Assert.Throws<DataValidationException>(() => GovernorLoader.Load(json, 1));
        }

        /// <summary>Checks the real file with the real map, so a broken edit fails a test.</summary>
        [Test]
        public void GovernorsJson_LoadsWithoutErrors()
        {
            var folder = Path.Combine(Application.streamingAssetsPath, "Data");
            var map = ProvinceLoader.Load(File.ReadAllText(Path.Combine(folder, "provinces.json")));
            var json = File.ReadAllText(Path.Combine(folder, "governors.json"));

            Assert.DoesNotThrow(() => GovernorLoader.Load(json, map.Count));
        }
    }
}
