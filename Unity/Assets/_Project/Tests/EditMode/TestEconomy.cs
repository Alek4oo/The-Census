using Census.Core.Data;
using Census.Core.Simulation;

namespace Census.Core.Tests
{
    /// <summary>
    /// The economy numbers used by the tests, and provinces made with them. Fixed here, so that
    /// balancing the real economy.json does not break tests that check formulas. Local prices are switched off:
    /// every province pays the market price. LocalPricesTests switches them on.
    /// </summary>
    internal static class TestEconomy
    {
        public const string Json = @"{
          ""version"": 1,
          ""basePrices"": { ""Food"": 100, ""Wood"": 150, ""Stone"": 300 },
          ""outputPer1000Workers"": {
            ""Grain"": 58, ""Meat"": 52, ""Fish"": 52, ""Wood"": 60, ""Stone"": 45, ""Gold"": 40
          },
          ""jobsPerStationLevel"": 1500,
          ""classes"": {
            ""Peasants"": { ""sharePerMille"": 800, ""food"": 10, ""wood"": 3, ""stone"": 0, ""headTax"": 1000 },
            ""Craftsmen"": { ""sharePerMille"": 140, ""food"": 10, ""wood"": 3, ""stone"": 5, ""headTax"": 1500 },
            ""Merchants"": { ""sharePerMille"": 40, ""food"": 12, ""wood"": 4, ""stone"": 0, ""headTax"": 4000 },
            ""Elite"": { ""sharePerMille"": 20, ""food"": 15, ""wood"": 6, ""stone"": 20, ""headTax"": 0 }
          },
          ""productionTaxPerMille"": 100,
          ""taxLevelPerMille"": { ""Low"": 500, ""Normal"": 1000, ""High"": 1500 },
          ""salaryPerProvince"": 10,
          ""upkeepPerStationLevel"": 4,
          ""courtAndArmy"": 500,
          ""stationUpgrade"": { ""goldPerLevel"": 100, ""woodPerLevel"": 40, ""stonePerLevel"": 20, ""days"": 180 },
          ""localPricePerMille"": [1000]
        }";

        public static EconomyConfig Create() => EconomyLoader.Load(Json);

        /// <summary>A province state with this many people, divided into the usual social groups.</summary>
        public static ProvinceState Province(int provinceId, int ownerId, int population, int stationLevel = 1)
        {
            return new ProvinceState(provinceId, ownerId, PopGroup.Split(population, Create()), stationLevel,
                TestGovernors.Honest());
        }
    }
}
