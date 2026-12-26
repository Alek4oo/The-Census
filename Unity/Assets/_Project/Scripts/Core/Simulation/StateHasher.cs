namespace Census.Core.Simulation
{
    /// <summary>
    /// Turns the whole state of a world into one number, a fingerprint. Two worlds with the same
    /// hash are, for all practical purposes, the same. Uses the FNV-1a algorithm; GetHashCode is not
    /// suitable, because for text it changes every time the program starts.
    /// </summary>
    public static class StateHasher
    {
        // The two constants that belong to 64-bit FNV-1a.
        private const ulong OffsetBasis = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        /// <summary>
        /// Every value that changes during the game must be added here. A forgotten value means
        /// that the determinism tests cannot notice a difference in it.
        /// </summary>
        public static ulong Hash(World world)
        {
            var hash = OffsetBasis;

            hash = Add(hash, world.Clock.DayNumber);
            hash = Add(hash, unchecked((long)world.Random.State));
            hash = Add(hash, world.Events.Count);

            foreach (var good in world.Market.Goods)
            {
                hash = Add(hash, good.Price);
                hash = Add(hash, good.Supply);
                hash = Add(hash, good.Need);
                hash = Add(hash, good.Demand);
                hash = Add(hash, good.ConstructionDemand);
            }

            foreach (var country in world.Countries)
            {
                hash = Add(hash, country.Id);
                hash = Add(hash, country.Treasury);
                hash = Add(hash, country.LastBudget.ProductionTax);
                hash = Add(hash, country.LastBudget.HeadTax);
                hash = Add(hash, country.LastBudget.GoldMines);
                hash = Add(hash, country.LastBudget.Salaries);
                hash = Add(hash, country.LastBudget.StationUpkeep);
                hash = Add(hash, country.LastBudget.CourtAndArmy);
            }

            foreach (var province in world.Provinces)
            {
                hash = Add(hash, province.ProvinceId);
                hash = Add(hash, province.OwnerId);
                hash = Add(hash, (int)province.TaxLevel);
                hash = Add(hash, province.Station.Level);
                hash = Add(hash, province.Station.UpgradeDoneDay ?? -1); // no day is negative
                hash = Add(hash, province.Station.LastOutput);
                hash = Add(hash, province.HarvestPerMille);

                foreach (var group in province.Groups)
                {
                    hash = Add(hash, group.Size);
                    hash = Add(hash, group.FoodSum);
                    hash = Add(hash, group.ComfortSum);
                }
            }

            return hash;
        }

        /// <summary>Mixes the 8 bytes of one number into the hash, one byte at a time.</summary>
        private static ulong Add(ulong hash, long value)
        {
            unchecked // overflow is part of the algorithm
            {
                for (var i = 0; i < 8; i++)
                {
                    hash ^= (byte)(value >> (i * 8));
                    hash *= Prime;
                }
                return hash;
            }
        }
    }
}
