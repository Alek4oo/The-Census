using System.IO;
using Census.Core.Data;
using Census.Core.Simulation;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>A new game with the real provinces.json and economy.json, for tests of the balance.</summary>
    internal static class RealGame
    {
        public static GameSimulation Create(ulong seed)
        {
            var data = Path.Combine(Application.streamingAssetsPath, "Data");
            return GameSimulation.CreateNew(
                ProvinceLoader.Load(File.ReadAllText(Path.Combine(data, "provinces.json"))),
                EconomyLoader.Load(File.ReadAllText(Path.Combine(data, "economy.json"))), seed);
        }
    }
}
