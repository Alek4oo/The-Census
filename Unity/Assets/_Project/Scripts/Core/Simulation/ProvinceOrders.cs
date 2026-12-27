using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What the player knows about one of their own provinces because they ordered it: the tax and the station.
    /// Nobody can lie about these, unlike the population and the income, which will come from the governor.
    /// </summary>
    public sealed class ProvinceOrders
    {
        public TaxLevel TaxLevel { get; }

        public int StationLevel { get; }

        /// <summary>When the upgrade will be finished, or null if nobody is working on the station.</summary>
        public DateTime? UpgradeDoneDate { get; }

        /// <summary>The price of the next level in gold today, or null if there is no next level.</summary>
        public long? UpgradeCost { get; }

        public ProvinceOrders(TaxLevel taxLevel, int stationLevel, DateTime? upgradeDoneDate, long? upgradeCost)
        {
            TaxLevel = taxLevel;
            StationLevel = stationLevel;
            UpgradeDoneDate = upgradeDoneDate;
            UpgradeCost = upgradeCost;
        }
    }
}
