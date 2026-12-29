using System.Collections.Generic;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>How many borders there are between provinces, by the neighbours in provinces.json.</summary>
    internal static class MapDistances
    {
        /// <summary>
        /// For each province: the number of borders to the nearest of these provinces (0 for themselves).
        /// Provinces that cannot be reached by land are not in the result.
        /// Breadth-first search from all of them at once: first they (0), then their neighbours (1), then the
        /// neighbours of those (2) and so on. The first time a province is reached is by the shortest way.
        /// </summary>
        public static Dictionary<int, int> BordersToNearest(ProvinceRegistry map, IEnumerable<int> provinceIds)
        {
            var distances = new Dictionary<int, int>();
            var waiting = new Queue<int>();
            foreach (var id in provinceIds)
            {
                distances.Add(id, 0);
                waiting.Enqueue(id);
            }

            while (waiting.Count > 0)
            {
                var id = waiting.Dequeue();
                foreach (var neighbour in map.GetById(id).NeighborIds)
                {
                    if (distances.ContainsKey(neighbour))
                        continue;
                    distances.Add(neighbour, distances[id] + 1);
                    waiting.Enqueue(neighbour);
                }
            }
            return distances;
        }
    }
}
