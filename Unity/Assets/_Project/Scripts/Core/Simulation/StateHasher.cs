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
            foreach (var (day, waiting) in world.Events.Waiting)
            {
                hash = Add(hash, day);
                // Otherwise a different number in a report would stay unnoticed until it arrives.
                if (waiting is ReportArrived arrival)
                    hash = AddProvinceReport(hash, arrival.Report);
            }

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
                hash = AddBudget(hash, country.LastBudget);
            }

            foreach (var province in world.Provinces)
            {
                hash = Add(hash, province.ProvinceId);
                hash = Add(hash, province.OwnerId);
                hash = Add(hash, (int)province.TaxLevel);
                hash = Add(hash, province.Station.Level);
                hash = Add(hash, province.Station.UpgradeDoneDay ?? -1); // no day is negative
                hash = Add(hash, province.Station.LastOutput);
                hash = Add(hash, province.YieldPerMille);
                hash = AddGovernor(hash, province.Governor);
                hash = AddDeclaration(hash, province.LastDeclaration);

                foreach (var group in province.Groups)
                {
                    hash = Add(hash, group.Size);
                    hash = Add(hash, group.FoodSum);
                    hash = Add(hash, group.ComfortSum);
                }
            }

            foreach (var report in world.Knowledge.Reports)
                hash = AddProvinceReport(hash, report);
            return AddReport(hash, world.Knowledge.LatestEconomy);
        }

        private static ulong AddGovernor(ulong hash, Governor governor)
        {
            hash = Add(hash, governor.NameIndex);
            hash = Add(hash, governor.Honesty);
            hash = Add(hash, governor.Loyalty);
            hash = Add(hash, governor.AppointedOn.Ticks);
            hash = Add(hash, governor.HiddenPopulationPerMille);
            hash = Add(hash, governor.HiddenOutputPerMille);
            return Add(hash, governor.StolenGold);
        }

        private static ulong AddProvinceReport(ulong hash, ProvinceReport report)
        {
            hash = Add(hash, report.ProvinceId);
            hash = Add(hash, (int)report.Source);
            hash = Add(hash, report.WrittenOn.Ticks);
            hash = Add(hash, report.ArrivesOn.Ticks);
            hash = AddDeclaration(hash, report.Declaration);
            return Add(hash, report.TaxSent);
        }

        private static ulong AddDeclaration(ulong hash, Declaration declaration)
        {
            if (declaration == null)
                return Add(hash, 0);

            foreach (var size in declaration.GroupSizes)
                hash = Add(hash, size);
            return Add(hash, declaration.Output);
        }

        private static ulong AddBudget(ulong hash, MonthlyBudget budget)
        {
            hash = Add(hash, budget.ProductionTax);
            hash = Add(hash, budget.HeadTax);
            hash = Add(hash, budget.GoldMines);
            hash = Add(hash, budget.Salaries);
            hash = Add(hash, budget.StationUpkeep);
            return Add(hash, budget.CourtAndArmy);
        }

        private static ulong AddReport(ulong hash, EconomyReport report)
        {
            if (report == null)
                return Add(hash, 0);

            hash = Add(hash, report.Date.Ticks);
            foreach (var good in report.Goods)
            {
                hash = Add(hash, good.Output);
                hash = Add(hash, good.Need);
                hash = Add(hash, good.Price);
                hash = Add(hash, good.PreviousPrice);
            }
            return AddBudget(hash, report.Budget);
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
