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

        private const long StartTreasury = 1000;

        private static readonly DateTime StartDate = new DateTime(1768, 1, 1);

        public static World CreateNew(ProvinceRegistry map, EconomyConfig economy, GovernorConfig governors,
            ulong seed)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            if (economy == null)
                throw new ArgumentNullException(nameof(economy));
            if (governors == null)
                throw new ArgumentNullException(nameof(governors));

            var countries = new[] { new Country(OttomanEmpireId, "Ottoman Empire", StartTreasury) };
            var provinces = map.All.Select(p => new ProvinceState(p.Id, OttomanEmpireId,
                PopGroup.Split(p.StartPopulation, economy), p.StartStationLevel));

            return new World(map, economy, governors, new SimClock(StartDate), new DeterministicRandom(seed),
                countries, provinces);
        }
    }
}
