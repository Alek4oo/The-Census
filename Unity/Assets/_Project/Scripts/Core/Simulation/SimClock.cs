using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The calendar of the game: which day it is and whether a new month or year has just begun.
    /// It knows nothing about real time; Unity (or a test) decides when the next day comes.
    /// </summary>
    public sealed class SimClock
    {
        /// <summary>Current in-game date. The time of day is always midnight.</summary>
        public DateTime Date { get; private set; }

        /// <summary>Days passed since the start, 0 on the first day. Used to schedule events.</summary>
        public int DayNumber { get; private set; }

        public bool IsMonthStart => Date.Day == 1;

        public bool IsYearStart => Date.Month == 1 && Date.Day == 1;

        public SimClock(DateTime startDate)
        {
            Date = startDate.Date;
        }

        /// <summary>Moves to the next day. Internal, so the Unity layer cannot skip the simulation.</summary>
        internal void AdvanceDay()
        {
            Date = Date.AddDays(1);
            DayNumber++;
        }
    }
}
