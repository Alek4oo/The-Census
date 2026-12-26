using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Model
{
    /// <summary>
    /// Static data for one province: who it is, its colour on the ID map and its neighbours.
    /// Immutable: everything is set in the constructor and never changes during a game.
    /// </summary>
    public sealed class Province
    {
        /// <summary>The highest level of a province's resource station (GDD, section 3).</summary>
        public const int MaxStationLevel = 5;

        /// <summary>Unique number, starting at 1. 0 is reserved for "no province".</summary>
        public int Id { get; }

        /// <summary>Stable English key used in data files, e.g. "philippopolis".</summary>
        public string Key { get; }

        /// <summary>Name shown to the player, e.g. "Philippopolis".</summary>
        public string Name { get; }

        /// <summary>Colour on the province ID map packed as 0xRRGGBB, e.g. 0xBBF26D.</summary>
        public int ColorKey { get; }

        public ResourceType Resource { get; }

        public bool IsCapital { get; }

        /// <summary>Ids of provinces that share a border with this one.</summary>
        public IReadOnlyList<int> NeighborIds { get; }

        /// <summary>People living here at the start of a new game.</summary>
        public int StartPopulation { get; }

        /// <summary>Level of the resource station at the start of a new game, 1 to MaxStationLevel.</summary>
        public int StartStationLevel { get; }

        /// <summary>
        /// The start values are optional only for tests that do not care about them. In provinces.json
        /// they are required (see Data.ProvinceLoader).
        /// </summary>
        public Province(int id, string key, string name, int colorKey, ResourceType resource,
            bool isCapital, IEnumerable<int> neighborIds, int startPopulation = 10000, int startStationLevel = 1)
        {
            if (id <= 0)
                throw new ArgumentException("Province id must be positive.", nameof(id));
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Province key must not be empty.", nameof(key));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Province name must not be empty.", nameof(name));
            if (colorKey < 0 || colorKey > 0xFFFFFF)
                throw new ArgumentOutOfRangeException(nameof(colorKey), "Colour must be 0xRRGGBB.");
            if (neighborIds == null)
                throw new ArgumentNullException(nameof(neighborIds));

            if (startPopulation <= 0)
                throw new ArgumentOutOfRangeException(nameof(startPopulation), "Population must be positive.");
            if (startStationLevel < 1 || startStationLevel > MaxStationLevel)
                throw new ArgumentOutOfRangeException(nameof(startStationLevel),
                    $"Station level must be from 1 to {MaxStationLevel}.");

            // Copy the list so a caller cannot change the province's neighbours afterwards.
            var neighbors = neighborIds.ToArray();
            if (neighbors.Contains(id))
                throw new ArgumentException($"Province {id} cannot be its own neighbour.", nameof(neighborIds));

            Id = id;
            Key = key;
            Name = name;
            ColorKey = colorKey;
            Resource = resource;
            IsCapital = isCapital;
            NeighborIds = Array.AsReadOnly(neighbors);
            StartPopulation = startPopulation;
            StartStationLevel = startStationLevel;
        }

        public override string ToString() => $"{Id} {Name}";
    }
}
