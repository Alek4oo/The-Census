namespace Census.Core.Simulation
{
    /// <summary>
    /// Every 1 January decides how good the harvest will be in the new year. Part of it is the weather
    /// of the whole empire. With only local luck, good and bad harvests in many provinces would
    /// cancel each other out and the price of food would hardly move.
    /// </summary>
    public sealed class HarvestSystem : ISimulationSystem
    {
        // In 1/1000 above or below a normal harvest, so together from 820 to 1180.
        private const int MaxEmpireChange = 80;
        private const int MaxLocalChange = 100;

        public TickRate Rate => TickRate.Yearly;

        public void Tick(World world)
        {
            var empire = world.Random.NextInt(-MaxEmpireChange, MaxEmpireChange + 1);
            foreach (var province in world.Provinces)
            {
                var local = world.Random.NextInt(-MaxLocalChange, MaxLocalChange + 1);
                province.HarvestPerMille = ProvinceState.NormalHarvest + empire + local;
            }
        }
    }
}
