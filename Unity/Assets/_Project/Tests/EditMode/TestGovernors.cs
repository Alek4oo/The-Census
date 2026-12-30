using System;
using System.Linq;
using Census.Core.Data;
using Census.Core.Simulation;

namespace Census.Core.Tests
{
    /// <summary>
    /// The governor numbers used by the tests. Fixed here, so that balancing the real governors.json does not
    /// break tests that check formulas. Everybody is honest (honestFrom is 0) and the starting population is
    /// exactly the one of the map; tests about lies change this.
    /// </summary>
    internal static class TestGovernors
    {
        /// <summary>For how many provinces there are names.</summary>
        public const int MaxProvinces = 6;

        public const string Json = @"{
          ""version"": 1,
          ""names"": [""Ahmed"", ""Bekir"", ""Davud"", ""Emin"", ""Halil"", ""Osman""],
          ""startLoyalty"": { ""min"": 30, ""max"": 90 },
          ""honestFrom"": 0,
          ""disloyalBelow"": 50,
          ""hiddenPerMillePerGreed"": 3,
          ""maxHiddenPerMille"": 400,
          ""populationStepPerMille"": 10,
          ""outputStepPerMille"": 50,
          ""courierDaysPerBorder"": 10,
          ""startPopulationSpreadPerMille"": 0
        }";

        /// <summary>A governor who hides nothing.</summary>
        public static Governor Honest() => new Governor(0, 100, 80, new DateTime(1768, 1, 1));

        public static GovernorConfig Create() => GovernorLoader.Load(Json, MaxProvinces);

        /// <summary>The same rules, but governors with honesty below 80 lie, as in the real game.</summary>
        public static GovernorConfig CreateWithLies()
        {
            return GovernorLoader.Load(Json.Replace(@"""honestFrom"": 0", @"""honestFrom"": 80"), MaxProvinces);
        }

        /// <summary>The same rules, with enough names for a bigger map.</summary>
        public static GovernorConfig CreateFor(int provinceCount)
        {
            var moreNames = Enumerable.Range(1, provinceCount).Select(i => $"\"Governor {i}\", ");
            return GovernorLoader.Load(Json.Replace("[", "[" + string.Concat(moreNames)), provinceCount);
        }
    }
}
