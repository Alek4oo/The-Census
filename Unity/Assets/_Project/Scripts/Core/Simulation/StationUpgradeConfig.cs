using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What it takes to raise a station by one level. The amounts are for a station of level 1;
    /// from level 2 to 3 it takes twice as much, from 3 to 4 three times as much, and so on.
    /// </summary>
    public sealed class StationUpgradeConfig
    {
        /// <summary>Gold for the builders.</summary>
        public int GoldPerLevel { get; }

        /// <summary>Units of wood, bought at the price in the province.</summary>
        public int WoodPerLevel { get; }

        /// <summary>Units of stone, bought at the price in the province.</summary>
        public int StonePerLevel { get; }

        /// <summary>How many days the work takes, the same for every level.</summary>
        public int Days { get; }

        public StationUpgradeConfig(int goldPerLevel, int woodPerLevel, int stonePerLevel, int days)
        {
            if (goldPerLevel < 0 || woodPerLevel < 0 || stonePerLevel < 0)
                throw new ArgumentException("The cost of an upgrade must not be negative.");
            if (days < 1)
                throw new ArgumentOutOfRangeException(nameof(days), "An upgrade must take at least one day.");

            GoldPerLevel = goldPerLevel;
            WoodPerLevel = woodPerLevel;
            StonePerLevel = stonePerLevel;
            Days = days;
        }
    }
}
