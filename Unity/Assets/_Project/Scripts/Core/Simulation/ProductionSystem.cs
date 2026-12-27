using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month each station produces the resource of its province:
    ///   workers = min(jobs at the station, half of the peasants and craftsmen)
    ///   output  = workers * output of one worker (food also depends on the harvest)
    /// </summary>
    public sealed class ProductionSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            foreach (var province in world.Provinces)
            {
                var resource = world.Map.GetById(province.ProvinceId).Resource;

                // One worker makes OutputPer1000Workers thousandths, so this is already in 1/1000 of a unit.
                var output = (long)Workers(province, world.Economy) * world.Economy.OutputPer1000Workers(resource);
                if (resource.ToGood() == Good.Food)
                    output = output * province.HarvestPerMille / 1000;

                province.Station.LastOutput = output;
            }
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
