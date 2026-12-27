using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    public class EconomyLoaderTests
    {
        /// <summary>Changes one thing in the valid JSON and returns the errors that the loader reports.</summary>
        private static string[] ErrorsAfter(string valid, string broken)
        {
            Assert.That(TestEconomy.Json, Does.Contain(valid), "The test must really change something");
            var json = TestEconomy.Json.Replace(valid, broken);
            return Assert.Throws<DataValidationException>(() => EconomyLoader.Load(json)).Errors.ToArray();
        }

        [Test]
        public void Load_ValidJson_ReadsAllNumbers()
        {
            var economy = EconomyLoader.Load(TestEconomy.Json);

            Assert.That(economy.BasePrice(Good.Wood), Is.EqualTo(150));
            Assert.That(economy.OutputPer1000Workers(ResourceType.Gold), Is.EqualTo(40));
            Assert.That(economy.JobsPerStationLevel, Is.EqualTo(1500));
            Assert.That(economy.ProductionTaxPerMille, Is.EqualTo(100));
            Assert.That(economy.TaxLevelPerMille(TaxLevel.High), Is.EqualTo(1500));
            Assert.That(economy.SalaryPerProvince, Is.EqualTo(10));
            Assert.That(economy.UpkeepPerStationLevel, Is.EqualTo(4));
            Assert.That(economy.CourtAndArmy, Is.EqualTo(500));
            Assert.That(economy.StationUpgrade.GoldPerLevel, Is.EqualTo(100));
            Assert.That(economy.StationUpgrade.WoodPerLevel, Is.EqualTo(40));
            Assert.That(economy.StationUpgrade.StonePerLevel, Is.EqualTo(20));
            Assert.That(economy.StationUpgrade.Days, Is.EqualTo(180));
            Assert.That(economy.LocalPricePerMille(5), Is.EqualTo(1000));

            var elite = economy.Class(SocialClass.Elite);
            Assert.That(elite.SharePerMille, Is.EqualTo(20));
            Assert.That(elite.Need(Good.Food), Is.EqualTo(15));
            Assert.That(elite.Need(Good.Wood), Is.EqualTo(6));
            Assert.That(elite.Need(Good.Stone), Is.EqualTo(20));
            Assert.That(economy.Class(SocialClass.Merchants).HeadTax, Is.EqualTo(4000));
        }

        [TestCase(@"""Stone"": 300", @"""Stone"": null", "basePrices.Stone: missing")]
        [TestCase(@", ""Stone"": 300", "", "basePrices.Stone: missing")]
        [TestCase(@"""Food"": 100", @"""Food"": -1", "basePrices.Food: -1 is less than 1")]
        [TestCase(@"""Food"": 100", @"""Food"": 0", "basePrices.Food: 0 is less than 1")]
        [TestCase(@"""Fish"": 52, ", "", "outputPer1000Workers.Fish: missing")]
        [TestCase(@"""jobsPerStationLevel"": 1500,", "", "jobsPerStationLevel: missing")]
        [TestCase(@"""sharePerMille"": 800", @"""sharePerMille"": 700", "the shares add up to 900, not 1000")]
        [TestCase(@", ""headTax"": 4000", "", "classes.Merchants.headTax: missing")]
        [TestCase(@"""food"": 15", @"""food"": -15", "classes.Elite.food: -15 is less than 0")]
        [TestCase(@"""productionTaxPerMille"": 100", @"""productionTaxPerMille"": 1001", "more than 1000")]
        [TestCase(@", ""High"": 1500", "", "taxLevelPerMille.High: missing")]
        [TestCase(@"""courtAndArmy"": 500", @"""courtAndArmy"": 0.5", "Invalid JSON")]
        [TestCase(@"""woodPerLevel"": 40, ", "", "stationUpgrade.woodPerLevel: missing")]
        [TestCase(@"""days"": 180", @"""days"": 0", "stationUpgrade.days: 0 is less than 1")]
        [TestCase("[1000]", "[]", "localPricePerMille: missing")]
        [TestCase("[1000]", "[0, 1000]", "localPricePerMille[0]: 0 is less than 1")]
        [TestCase("[1000]", "[1000, 900]", "localPricePerMille[1]: 900 is less than the number before it")]
        public void Load_OneMistake_ReportsIt(string valid, string broken, string expectedError)
        {
            Assert.That(ErrorsAfter(valid, broken).Single(), Does.Contain(expectedError));
        }

        [Test]
        public void Load_MisspelledName_ReportsTheWrongAndTheMissingName()
        {
            var errors = ErrorsAfter(@"""Craftsmen""", @"""Craftsman""");

            Assert.That(errors, Has.Some.Contains("unknown name 'Craftsman'"));
            Assert.That(errors, Has.Some.Contains("classes.Craftsmen: missing"));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("{ not json")]
        [TestCase("{}")]
        public void Load_EmptyOrBrokenJson_Throws(string json)
        {
            Assert.Throws<DataValidationException>(() => EconomyLoader.Load(json));
        }

        /// <summary>Checks the real file, so a broken edit fails a test.</summary>
        [Test]
        public void EconomyJson_LoadsWithoutErrors()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "economy.json");
            Assert.DoesNotThrow(() => EconomyLoader.Load(File.ReadAllText(path)));
        }
    }
}
