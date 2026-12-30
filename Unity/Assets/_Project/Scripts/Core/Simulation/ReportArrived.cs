using System;

namespace Census.Core.Simulation
{
    /// <summary>The day on which a courier reaches the capital: from now on the player knows the report.</summary>
    internal sealed class ReportArrived : IScheduledEvent
    {
        public ProvinceReport Report { get; }

        public ReportArrived(ProvinceReport report)
        {
            Report = report ?? throw new ArgumentNullException(nameof(report));
        }

        public void Apply(World world) => world.Knowledge.Receive(Report);
    }
}
