namespace Census.Core.Simulation
{
    /// <summary>How often a system runs.</summary>
    public enum TickRate
    {
        Daily,
        Monthly,
        Yearly
    }

    /// <summary>
    /// One set of rules that changes the world as time passes, e.g. population growth or the market.
    /// Must take all randomness from World.Random and must not remember anything between ticks;
    /// everything that has to be saved belongs in World.
    /// </summary>
    public interface ISimulationSystem
    {
        TickRate Rate { get; }

        void Tick(World world);
    }
}
