using System.IO;
using Census.Core.Data;
using Census.Core.Simulation;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>A new game with the real files from StreamingAssets/Data, for tests of the balance.</summary>
    internal static class RealGame
    {
        public static GameSimulation Create(ulong seed)
        {
            var data = Path.Combine(Application.streamingAssetsPath, "Data");
            var map = ProvinceLoader.Load(File.ReadAllText(Path.Combine(data, "provinces.json")));
            var economy = EconomyLoader.Load(File.ReadAllText(Path.Combine(data, "economy.json")));
            var governors = GovernorLoader.Load(File.ReadAllText(Path.Combine(data, "governors.json")), map.Count);
            return GameSimulation.CreateNew(map, economy, governors, seed);
        }
    }
}
