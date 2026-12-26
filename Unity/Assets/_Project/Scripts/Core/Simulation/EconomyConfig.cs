using System;
using System.Collections.Generic;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// All balance numbers of the economy, read from economy.json (see Data.EconomyLoader).
    /// Immutable: they are the rules of the game and never change while it runs.
    /// </summary>
    public sealed class EconomyConfig
    {
        private readonly Dictionary<Good, int> _basePrices;
        private readonly Dictionary<ResourceType, int> _outputPer1000Workers;
        private readonly Dictionary<SocialClass, SocialClassConfig> _classes;
        private readonly Dictionary<TaxLevel, int> _taxLevelPerMille;

        /// <summary>How many workers one level of a station can use.</summary>
        public int JobsPerStationLevel { get; }

        /// <summary>Tax on the value of everything produced, in 1/1000, at the normal tax level.</summary>
        public int ProductionTaxPerMille { get; }

        /// <summary>Gold per month for the officials of one province.</summary>
        public int SalaryPerProvince { get; }

        /// <summary>Gold per month for each level of each station.</summary>
        public int UpkeepPerStationLevel { get; }

        /// <summary>Gold per month for the court and the army.</summary>
        public int CourtAndArmy { get; }

        /// <summary>The price and the time of raising a station by one level.</summary>
        public StationUpgradeConfig StationUpgrade { get; }

        /// <summary>Throws ArgumentException if a good, resource, class or tax level has no number.</summary>
        public EconomyConfig(IReadOnlyDictionary<Good, int> basePrices,
            IReadOnlyDictionary<ResourceType, int> outputPer1000Workers, int jobsPerStationLevel,
            IReadOnlyDictionary<SocialClass, SocialClassConfig> classes, int productionTaxPerMille,
            IReadOnlyDictionary<TaxLevel, int> taxLevelPerMille, int salaryPerProvince,
            int upkeepPerStationLevel, int courtAndArmy, StationUpgradeConfig stationUpgrade)
        {
            _basePrices = CopyComplete(basePrices, nameof(basePrices));
            _outputPer1000Workers = CopyComplete(outputPer1000Workers, nameof(outputPer1000Workers));
            _classes = CopyComplete(classes, nameof(classes));
            _taxLevelPerMille = CopyComplete(taxLevelPerMille, nameof(taxLevelPerMille));
            JobsPerStationLevel = jobsPerStationLevel;
            ProductionTaxPerMille = productionTaxPerMille;
            SalaryPerProvince = salaryPerProvince;
            UpkeepPerStationLevel = upkeepPerStationLevel;
            CourtAndArmy = courtAndArmy;
            StationUpgrade = stationUpgrade ?? throw new ArgumentNullException(nameof(stationUpgrade));
        }

        /// <summary>The usual price of one unit, in 1/100 gold. The market price moves around it.</summary>
        public int BasePrice(Good good) => _basePrices[good];

        /// <summary>
        /// Units produced per month by 1000 workers. The same number is the output of one worker
        /// in 1/1000, so workers * OutputPer1000Workers is already an amount in thousandths.
        /// </summary>
        public int OutputPer1000Workers(ResourceType resource) => _outputPer1000Workers[resource];

        public SocialClassConfig Class(SocialClass socialClass) => _classes[socialClass];

        /// <summary>By how much a tax level multiplies the taxes, in 1/1000. Normal is 1000.</summary>
        public int TaxLevelPerMille(TaxLevel level) => _taxLevelPerMille[level];

        /// <summary>Copies the numbers, so nobody can change them later, and checks that none is missing.</summary>
        private static Dictionary<TKey, TValue> CopyComplete<TKey, TValue>(
            IReadOnlyDictionary<TKey, TValue> source, string name) where TKey : struct, Enum
        {
            if (source == null)
                throw new ArgumentNullException(name);

            var copy = new Dictionary<TKey, TValue>();
            foreach (TKey key in Enum.GetValues(typeof(TKey)))
            {
                if (!source.TryGetValue(key, out var value))
                    throw new ArgumentException($"There is no number for {key}.", name);
                copy.Add(key, value);
            }
            return copy;
        }
    }
}
