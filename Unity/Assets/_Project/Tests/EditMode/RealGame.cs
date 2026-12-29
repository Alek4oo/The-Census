using System;
using System.IO;
using Census.Core.Data;
using Census.Core.Simulation;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>A new game with the real files from StreamingAssets/Data, for tests of the balance.</summary>
    internal static class RealGame
    {
        public static GameSimulation Create(ulong seed) => Create(seed, json => json);

        /// <summary>Every province starts with exactly the population from provinces.json.</summary>
        public static GameSimulation CreateWithUsualPopulation(ulong seed)
        {
            return Create(seed, json => Change(json, "startPopulationSpreadPerMille", 0));
        }

        /// <summary>The usual population, and governors who hide nothing.</summary>
        public static GameSimulation CreateHonest(ulong seed)
        {
            return Create(seed,
                json => Change(Change(json, "startPopulationSpreadPerMille", 0), "honestFrom", 0));
        }

        private static string Change(string json, string name, int value)
        {
            var changed = JObject.Parse(json);
            changed[name] = value;
            return changed.ToString();
        }

        private static GameSimulation Create(ulong seed, Func<string, string> changeGovernors)
        {
            var data = Path.Combine(Application.streamingAssetsPath, "Data");
            var map = ProvinceLoader.Load(File.ReadAllText(Path.Combine(data, "provinces.json")));
            var economy = EconomyLoader.Load(File.ReadAllText(Path.Combine(data, "economy.json")));
            var governors = GovernorLoader.Load(
                changeGovernors(File.ReadAllText(Path.Combine(data, "governors.json"))), map.Count);
            return GameSimulation.CreateNew(map, economy, governors, seed);
        }
    }
}
