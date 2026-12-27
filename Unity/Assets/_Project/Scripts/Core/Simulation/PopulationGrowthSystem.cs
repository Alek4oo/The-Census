using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every 1 January each social group in each province grows or shrinks, depending on how well its needs
    /// were met during the year. This is what keeps the game in balance: more people need more food, and when
    /// there is not enough of it, they stop growing.
    /// </summary>
    public sealed class PopulationGrowthSystem : ISimulationSystem
    {
        private const int MonthsPerYear = 12;

        // Per mille (1/1000) instead of a float, so the result is the same on every computer.
        private const int BaseGrowth = 4;
        private const int MaxComfortGrowth = 4;
        private const int HungerDivisor = 5;

        public TickRate Rate => TickRate.Yearly;

        public void Tick(World world)
        {
            foreach (var group in world.Provinces.SelectMany(p => p.Groups))
            {
                var growth = GrowthPerMille(group.FoodSum / MonthsPerYear, group.ComfortSum / MonthsPerYear);

                // The random part rounds up or down by chance. Without it, 80 people * 0.8% = 0.64 would
                // always become 0 and small groups would never grow.
                // long, because size * 1000 may not fit in an int.
                group.Size = (int)(((long)group.Size * (1000 + growth) + world.Random.NextInt(0, 1000)) / 1000);

                group.FoodSum = 0;
                group.ComfortSum = 0;
            }
        }

        /// <summary>
        /// Growth for one year in 1/1000. Food and comfort are the average of the year, from 0 (nothing)
        /// to 1000 (all needs met):
        ///   all needs met: +8;  food 96%: 0;  food 50%: -92;  no food and no wood: -196
        /// </summary>
        internal static int GrowthPerMille(int food, int comfort)
        {
            return BaseGrowth + MaxComfortGrowth * comfort / 1000 - (1000 - food) / HungerDivisor;
        }
    }
}
