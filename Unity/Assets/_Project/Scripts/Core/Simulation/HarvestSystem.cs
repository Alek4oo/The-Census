using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every 1 January decides how much each province will produce in the new year. Every resource has
    /// local luck. If mines and forests always gave the same, one look at a report would show who lies.
    /// Food also depends on the weather of the whole empire. With only local luck, good and bad harvests
    /// in many provinces would cancel each other out and the price of food would hardly move.
    /// </summary>
    public sealed class HarvestSystem : ISimulationSystem
    {
        // In 1/1000 above or below a normal year: from 820 to 1180 for food, from 900 to 1100 for the rest.
        private const int MaxEmpireChange = 80;
        private const int MaxLocalChange = 100;

        public TickRate Rate => TickRate.Yearly;

        public void Tick(World world)
        {
            var empire = world.Random.NextInt(-MaxEmpireChange, MaxEmpireChange + 1);
            foreach (var province in world.Provinces)
            {
                var local = world.Random.NextInt(-MaxLocalChange, MaxLocalChange + 1);
                var isFood = world.Map.GetById(province.ProvinceId).Resource.ToGood() == Good.Food;
                province.YieldPerMille = ProvinceState.NormalYield + local + (isFood ? empire : 0);
            }
        }
    }
}
