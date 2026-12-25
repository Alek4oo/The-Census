namespace Census.Core.Simulation
{
    /// <summary>
    /// Something that will happen on a given day, e.g. a governor's report that arrives 30 days
    /// after it was sent. Scheduled through World.Events.
    /// </summary>
    public interface IScheduledEvent
    {
        /// <summary>Called once, on the day the event is due.</summary>
        void Apply(World world);
    }
}
