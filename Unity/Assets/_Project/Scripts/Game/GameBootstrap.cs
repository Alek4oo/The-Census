using System.IO;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using UnityEngine;

namespace Census.Game
{
    /// <summary>
    /// The one place that knows where the game data lives. Loads provinces.json, economy.json
    /// and governors.json at start, creates a new game from them and hands the map and the game to the rest
    /// (map, panels, SimulationDriver).
    /// Runs before other scripts so they can use Provinces and Simulation in their own Awake/Start.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("The same seed always gives the same game.")]
        [SerializeField] private ulong seed = 42;

        public ProvinceRegistry Provinces { get; private set; }

        /// <summary>The running game, or null if the data failed to load.</summary>
        public GameSimulation Simulation { get; private set; }

        private void Awake()
        {
            var folder = Path.Combine(Application.streamingAssetsPath, "Data");
            try
            {
                Provinces = ProvinceLoader.Load(File.ReadAllText(Path.Combine(folder, "provinces.json")));
                Debug.Log($"Loaded {Provinces.Count} provinces");
                var economy = EconomyLoader.Load(File.ReadAllText(Path.Combine(folder, "economy.json")));
                var governors = GovernorLoader.Load(File.ReadAllText(Path.Combine(folder, "governors.json")),
                    Provinces.Count);
                Simulation = GameSimulation.CreateNew(Provinces, economy, governors, seed);
            }
            catch (DataValidationException e)
            {
                Debug.LogError(e.Message);
            }
            catch (IOException e)
            {
                Debug.LogError($"Cannot read the game data in {folder}: {e.Message}");
            }
        }
    }
}
