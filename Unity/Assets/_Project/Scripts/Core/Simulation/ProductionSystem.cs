using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month each station produces the resource of its province:
    ///   workers = min(jobs at the station, half of the peasants and craftsmen)
    ///   output  = workers * output of one worker * how good the year is
    /// </summary>
    public sealed class ProductionSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            foreach (var province in world.Provinces)
                province.Station.LastOutput = MonthlyOutput(world, province);
        }

        /// <summary>What the station produces in one month, as things are now, in 1/1000 of a unit.</summary>
        internal static long MonthlyOutput(World world, ProvinceState province)
        {
            var resource = world.Map.GetById(province.ProvinceId).Resource;

            // One worker makes OutputPer1000Workers thousandths, so this is already in 1/1000 of a unit.
            var output = (long)Workers(province, world.Economy) * world.Economy.OutputPer1000Workers(resource);
            return output * province.YieldPerMille / 1000;
        }

        /// <summary>
        /// Workers are not separate people, only a number for the calculation. The other half of the
        /// peasants and craftsmen are children, old people and those who care for the home.
        /// </summary>
        private static int Workers(ProvinceState province, EconomyConfig economy)
        {
            var ableToWork = province.Groups
                .Where(g => g.Class == SocialClass.Peasants || g.Class == SocialClass.Craftsmen)
                .Sum(g => g.Size) / 2;
            return Math.Min(province.Station.Level * economy.JobsPerStationLevel, ableToWork);
        }
    }
}
