using System.IO;
using Census.Core.Data;
using Census.Core.Model;
using UnityEngine;

namespace Census.Game
{
    /// <summary>
    /// The one place that knows where the game data lives. Loads provinces.json at start
    /// and hands the result to the rest of the game (map, panels).
    /// Runs before other scripts so they can use Provinces in their own Awake/Start.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public ProvinceRegistry Provinces { get; private set; }

        private void Awake()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json");
            try
            {
                Provinces = ProvinceLoader.Load(File.ReadAllText(path));
                Debug.Log($"Заредени {Provinces.Count} провинции");
            }
            catch (DataValidationException e)
            {
                Debug.LogError(e.Message);
            }
            catch (IOException e)
            {
                Debug.LogError($"Не мога да прочета {path}: {e.Message}");
            }
        }
    }
}
