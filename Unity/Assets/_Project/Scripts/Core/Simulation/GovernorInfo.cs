using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What the player knows about a governor. His honesty and what he hides are missing on purpose: the player
    /// must find them out.
    /// </summary>
    public sealed class GovernorInfo
    {
        public string Name { get; }

        /// <summary>From 0 (ready to rebel) to 100. It says nothing about his honesty.</summary>
        public int Loyalty { get; }

        /// <summary>The first day on which he ruled the province.</summary>
        public DateTime AppointedOn { get; }

        public GovernorInfo(string name, int loyalty, DateTime appointedOn)
        {
            Name = name;
            Loyalty = loyalty;
            AppointedOn = appointedOn;
        }
    }
}
