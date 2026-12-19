using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Model
{
    /// <summary>
    /// Gives every province a colour index so that no two neighbours share one (map colouring).
    /// Greedy: provinces with the most neighbours go first, and each takes the free colour used
    /// least so far, so the colours are spread evenly. Same input, same result.
    /// </summary>
    public static class ProvinceColoring
    {
        /// <summary>Province id → colour index in [0, colorCount).</summary>
        public static IReadOnlyDictionary<int, int> Assign(ProvinceRegistry provinces, int colorCount)
        {
            if (provinces == null)
                throw new ArgumentNullException(nameof(provinces));
            if (colorCount < 1)
                throw new ArgumentOutOfRangeException(nameof(colorCount), "Need at least one colour.");

            var result = new Dictionary<int, int>();
            var uses = new int[colorCount];
            var order = provinces.All
                .OrderByDescending(p => p.NeighborIds.Count)
                .ThenBy(p => p.Id);

            foreach (var province in order)
            {
                var taken = new HashSet<int>();
                foreach (var neighborId in province.NeighborIds)
                    if (result.TryGetValue(neighborId, out var c))
                        taken.Add(c);

                var best = -1;
                for (var c = 0; c < colorCount; c++)
                    if (!taken.Contains(c) && (best < 0 || uses[c] < uses[best]))
                        best = c;

                if (best < 0)
                    throw new InvalidOperationException(
                        $"{colorCount} colours are not enough: all are used by the neighbours of province {province.Id}.");

                result.Add(province.Id, best);
                uses[best]++;
            }
            return result;
        }
    }
}
