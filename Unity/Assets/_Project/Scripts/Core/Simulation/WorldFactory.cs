using System;
using System.Collections.Generic;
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

        // The capital is under the eyes of the sultan, so its governor is the same in every game.
        private const int CapitalHonesty = Governor.MaxTrait;
        private const int CapitalLoyalty = 80;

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
            var random = new DeterministicRandom(seed);
            var provinces = CreateProvinces(map, economy, governors, random);

            var world = new World(map, economy, governors, new SimClock(StartDate), random, countries, provinces);
            GiveFirstReports(world);
            return world;
        }

        /// <summary>
        /// The player already knows something on the first day: one report from every province, written and
        /// arrived today. Nothing has been produced yet, so the governors write what a usual month brings.
        /// </summary>
        private static void GiveFirstReports(World world)
        {
            foreach (var province in world.Provinces.Where(p => p.OwnerId == OttomanEmpireId))
            {
                var declaration = Declaration.Of(province, ProductionSystem.MonthlyOutput(world, province));
                world.Knowledge.Receive(new ProvinceReport(province.ProvinceId, ReportSource.Governor, StartDate,
                    StartDate, declaration, TaxFormula.Sent(world, province, declaration).Total));
            }
        }

        /// <summary>
        /// Decides the truth that the player will have to find: how many people there really are and what the
        /// governors are like. The random numbers are always taken in the same order, province by province.
        /// </summary>
        private static List<ProvinceState> CreateProvinces(ProvinceRegistry map, EconomyConfig economy,
            GovernorConfig governors, DeterministicRandom random)
        {
            if (governors.Names.Count < map.Count)
                throw new ArgumentException($"There are not enough names for {map.Count} governors.",
                    nameof(governors));

            var freeNames = Enumerable.Range(0, governors.Names.Count).ToList();
            var provinces = new List<ProvinceState>();
            foreach (var province in map.All.OrderBy(p => p.Id))
            {
                var population = RandomPopulation(province, governors, random);
                var honesty = random.NextInt(0, Governor.MaxTrait + 1);
                var loyalty = random.NextInt(governors.StartLoyaltyMin, governors.StartLoyaltyMax + 1);
                var free = random.NextInt(0, freeNames.Count);
                var name = freeNames[free];
                freeNames.RemoveAt(free);

                // Only after its numbers are taken, so that the capital does not shift those of the others.
                if (province.IsCapital)
                {
                    honesty = CapitalHonesty;
                    loyalty = CapitalLoyalty;
                }

                // They ruled before the game began, so from the first day each hides as much as he wants.
                var governor = new Governor(name, honesty, loyalty, StartDate);
                governor.HiddenPopulationPerMille = LieFormula.HiddenPerMille(honesty, loyalty, governors);
                governor.HiddenOutputPerMille = LieFormula.HiddenOutputPerMille(
                    governor.HiddenPopulationPerMille, governors, random);

                provinces.Add(new ProvinceState(province.Id, OttomanEmpireId, PopGroup.Split(population, economy),
                    province.StartStationLevel, governor));
            }
            return provinces;
        }

        /// <summary>The number from provinces.json, a little up or down.</summary>
        private static int RandomPopulation(Province province, GovernorConfig governors, DeterministicRandom random)
        {
            var spread = governors.StartPopulationSpreadPerMille;
            var perMille = random.NextInt(1000 - spread, 1000 + spread + 1);
            // long, because population * 1000 may not fit in an int.
            return (int)((long)province.StartPopulation * perMille / 1000);
        }
    }
}
