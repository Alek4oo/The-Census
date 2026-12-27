using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Why the same good costs less in one province than in another: transport. There is one market with one
    /// price, but buyers pay less near the place where the good is produced and more far from it.
    /// The distances come from the map, so they are found once and never change.
    /// </summary>
    public sealed class LocalPrices
    {
        private readonly EconomyConfig _economy;

        // For each good: province id -> number of borders to the nearest producer.
        private readonly Dictionary<Good, Dictionary<int, int>> _distances;

        public LocalPrices(ProvinceRegistry map, EconomyConfig economy)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));

            _distances = Enum.GetValues(typeof(Good)).Cast<Good>().ToDictionary(g => g, g => FindDistances(map, g));
        }

        /// <summary>What a buyer in this province pays, in 1/100 gold, when the market price is marketPrice.</summary>
        public int Of(int provinceId, Good good, int marketPrice)
        {
            // If nobody produces the good, it is far from everywhere.
            var distance = _distances[good].TryGetValue(provinceId, out var found) ? found : int.MaxValue;
            // Never 0, because other formulas divide by the price.
            return Math.Max(1, (int)((long)marketPrice * _economy.LocalPricePerMille(distance) / 1000));
        }

        /// <summary>
        /// Breadth-first search from all producers at once: first the producers (0), then their neighbours (1),
        /// then the neighbours of those (2) and so on. The first time a province is reached is by the shortest way.
        /// </summary>
        private static Dictionary<int, int> FindDistances(ProvinceRegistry map, Good good)
        {
            var distances = map.All.Where(p => p.Resource.ToGood() == good).ToDictionary(p => p.Id, _ => 0);
            var waiting = new Queue<int>(distances.Keys);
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
