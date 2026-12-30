namespace Census.Core.Simulation
{
    /// <summary>
    /// What a country earned and paid in one month, line by line, in whole gold. The income is what reached the
    /// treasury, without what the governors kept.
    /// Expenses are positive numbers too; Balance subtracts them.
    /// </summary>
    public sealed class MonthlyBudget
    {
        /// <summary>The budget before the first month: nothing earned, nothing paid.</summary>
        public static readonly MonthlyBudget Empty = new MonthlyBudget(0, 0, 0, 0, 0, 0);

        /// <summary>Income: a part of the value of everything the stations produced.</summary>
        public long ProductionTax { get; }

        /// <summary>Income: paid by people for themselves; how much depends on their social class.</summary>
        public long HeadTax { get; }

        /// <summary>Income: the gold from the mines.</summary>
        public long GoldMines { get; }

        /// <summary>Expense: the officials of the provinces.</summary>
        public long Salaries { get; }

        /// <summary>Expense: keeping the stations in repair.</summary>
        public long StationUpkeep { get; }

        /// <summary>Expense: the court and the army.</summary>
        public long CourtAndArmy { get; }

        public long Income => ProductionTax + HeadTax + GoldMines;

        public long Expenses => Salaries + StationUpkeep + CourtAndArmy;

        /// <summary>By how much the treasury changed. Negative when the country lost money.</summary>
        public long Balance => Income - Expenses;

        public MonthlyBudget(long productionTax, long headTax, long goldMines,
            long salaries, long stationUpkeep, long courtAndArmy)
        {
            ProductionTax = productionTax;
            HeadTax = headTax;
            GoldMines = goldMines;
            Salaries = salaries;
            StationUpkeep = stationUpkeep;
            CourtAndArmy = courtAndArmy;
        }
    }
}
