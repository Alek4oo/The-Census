using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Data
{
    /// <summary>
    /// Checks the ID map against provinces.json: colours that are not provinces, provinces that
    /// have no pixels, and neighbours that the map and the JSON disagree on.
    /// </summary>
    public static class MapValidator
    {
        public static MapValidationReport Validate(ProvinceMap map)
        {
            var unknown = map.UnknownColors();
            var withoutPixels = map.PixelCountByProvince()
                .Where(kv => kv.Value == 0)
                .Select(kv => kv.Key)
                .OrderBy(id => id)
                .ToArray();

            var touching = new HashSet<(int, int)>(map.ProvinceContacts().Keys);
            var listed = new HashSet<(int, int)>();
            foreach (var p in map.Provinces.All)
                foreach (var n in p.NeighborIds)
                    listed.Add(p.Id < n ? (p.Id, n) : (n, p.Id));

            return new MapValidationReport(
                unknown,
                withoutPixels,
                touching.Except(listed).OrderBy(x => x).ToArray(),
                listed.Except(touching).OrderBy(x => x).ToArray());
        }
    }

    public sealed class MapValidationReport
    {
        /// <summary>Colours on the map that are neither a province nor reserved.</summary>
        public IReadOnlyList<int> UnknownColors { get; }

        /// <summary>Provinces in the JSON that have no pixels on the map (cannot be clicked).</summary>
        public IReadOnlyList<int> ProvincesWithoutPixels { get; }

        /// <summary>Provinces that touch on the map but are not neighbours in the JSON.</summary>
        public IReadOnlyList<(int, int)> MissingNeighbors { get; }

        /// <summary>Neighbours in the JSON that do not touch on the map.</summary>
        public IReadOnlyList<(int, int)> ExtraNeighbors { get; }

        public bool IsValid => UnknownColors.Count == 0 && ProvincesWithoutPixels.Count == 0
                               && MissingNeighbors.Count == 0 && ExtraNeighbors.Count == 0;

        public MapValidationReport(IReadOnlyList<int> unknownColors, IReadOnlyList<int> provincesWithoutPixels,
            IReadOnlyList<(int, int)> missingNeighbors, IReadOnlyList<(int, int)> extraNeighbors)
        {
            UnknownColors = unknownColors;
            ProvincesWithoutPixels = provincesWithoutPixels;
            MissingNeighbors = missingNeighbors;
            ExtraNeighbors = extraNeighbors;
        }

        /// <summary>One line per problem, empty when the map is valid.</summary>
        public IReadOnlyList<string> Problems()
        {
            var lines = new List<string>();
            lines.AddRange(UnknownColors.Select(c => $"Unknown colour #{c:X6} on the map."));
            lines.AddRange(ProvincesWithoutPixels.Select(id => $"Province {id} has no pixels on the map."));
            lines.AddRange(MissingNeighbors.Select(p => $"Provinces {p.Item1} and {p.Item2} touch on the map but are not neighbours in provinces.json."));
            lines.AddRange(ExtraNeighbors.Select(p => $"Provinces {p.Item1} and {p.Item2} are neighbours in provinces.json but do not touch on the map."));
            return lines;
        }
    }
}
