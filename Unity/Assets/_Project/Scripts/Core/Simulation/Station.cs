using System;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The one place in a province where its resource is produced: a farm, a pasture, a fishing port,
    /// a lumber camp, a quarry or a mine. What it produces is the resource of the Model.Province.
    /// </summary>
    public sealed class Station
    {
        /// <summary>From 1 to Province.MaxStationLevel. Each level has jobs for more workers.</summary>
        public int Level { get; internal set; }

        /// <summary>
        /// The day (SimClock.DayNumber) on which the station gets its next level, or null if nobody is working on it.
        /// Until then it produces as before.
        /// </summary>
        public int? UpgradeDoneDay { get; internal set; }

        /// <summary>What was produced last month, in 1/1000 of a unit. 0 before the first month.</summary>
        public long LastOutput { get; internal set; }

        public Station(int level)
        {
            if (level < 1 || level > Province.MaxStationLevel)
                throw new ArgumentOutOfRangeException(nameof(level),
                    $"Station level must be from 1 to {Province.MaxStationLevel}.");

            Level = level;
        }
    }
}
