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

        public Province(int id, string key, string name, int colorKey, ResourceType resource,
            bool isCapital, IEnumerable<int> neighborIds)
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
        }

        public override string ToString() => $"{Id} {Name}";
    }
}
