namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month each governor declares the people and the output of his province. It must run after
    /// ProductionSystem, so that he speaks about the month that has just ended.
    /// </summary>
    public sealed class DeclarationSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            foreach (var province in world.Provinces)
                province.LastDeclaration = Declaration.Of(province, province.Station.LastOutput);
        }
    }
}
