using System.IO;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using UnityEngine;

namespace Census.Game
{
    /// <summary>
    /// The one place that knows where the game data lives. Loads provinces.json at start, creates
    /// a new game from it and hands both to the rest of the game (map, panels, SimulationDriver).
    /// Runs before other scripts so they can use Provinces and Simulation in their own Awake/Start.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Tooltip("The same seed always gives the same game.")]
        [SerializeField] private ulong seed = 42;

        public ProvinceRegistry Provinces { get; private set; }

        /// <summary>The running game, or null if the provinces failed to load.</summary>
        public GameSimulation Simulation { get; private set; }

        private void Awake()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json");
            try
            {
                Provinces = ProvinceLoader.Load(File.ReadAllText(path));
                Debug.Log($"Loaded {Provinces.Count} provinces");
                Simulation = GameSimulation.CreateNew(Provinces, seed);
            }
            catch (DataValidationException e)
            {
                Debug.LogError(e.Message);
            }
            catch (IOException e)
            {
                Debug.LogError($"Cannot read {path}: {e.Message}");
            }
        }
    }
}
