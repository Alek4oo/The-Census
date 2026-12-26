namespace Census.Core.Simulation
{
    /// <summary>
    /// Once a year every province grows by a random -0.5% to +1.5%, the same for all its social groups.
    /// Temporary: growth will soon depend on how well the needs for food and wood were met.
    /// </summary>
    public sealed class PopulationGrowthSystem : ISimulationSystem
    {
        // Per mille (1/1000) instead of a float, so the result is the same on every computer.
        private const int MinGrowthPerMille = -5;
        private const int MaxGrowthPerMille = 15;

        public TickRate Rate => TickRate.Yearly;

        public void Tick(World world)
        {
            foreach (var province in world.Provinces)
            {
                var perMille = world.Random.NextInt(MinGrowthPerMille, MaxGrowthPerMille + 1);
                foreach (var group in province.Groups)
                {
                    // long, because size * perMille may not fit in an int.
                    group.Size += (int)((long)group.Size * perMille / 1000);
                }
            }
        }
    }
}
