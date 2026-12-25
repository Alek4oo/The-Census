using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>Builds the world as it is at the start of a new game: 1 January 1768.</summary>
    public static class WorldFactory
    {
        /// <summary>Id of the country the player controls.</summary>
        public const int OttomanEmpireId = 1;

        // Placeholder numbers, the same for every province. The economy step replaces them with real data.
        private const long StartTreasury = 1000;
        private const int StartPopulation = 10000;

        private static readonly DateTime StartDate = new DateTime(1768, 1, 1);

        public static World CreateNew(ProvinceRegistry map, ulong seed)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));

            var countries = new[] { new Country(OttomanEmpireId, "Ottoman Empire", StartTreasury) };
            var provinces = map.All.Select(p => new ProvinceState(p.Id, OttomanEmpireId, StartPopulation));

            return new World(map, new SimClock(StartDate), new DeterministicRandom(seed), countries, provinces);
        }
    }
}
