namespace Census.Core.Simulation
{
    /// <summary>
    /// Once a year every province grows by a random -0.5% to +1.5%.
    /// Temporary: the economy will replace this with growth that depends on needs and food.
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
                // long, because population * perMille may not fit in an int.
                province.Population += (int)((long)province.Population * perMille / 1000);
            }
        }
    }
}
