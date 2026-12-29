using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What the player is told about the economy of one month. It is made of the last reports that have arrived
    /// from the provinces, so far provinces are in it with older numbers. It never changes, even when the market
    /// does. The UI shows this and never the Market itself.
    /// </summary>
    public sealed class EconomyReport
    {
        /// <summary>The day on which the table was made. The reports in it are older.</summary>
        public DateTime Date { get; }

        /// <summary>One line for each good, in the order of the Good enum.</summary>
        public IReadOnlyList<GoodReport> Goods { get; }

        /// <summary>The income and the expenses of the state, line by line.</summary>
        public MonthlyBudget Budget { get; }

        public EconomyReport(DateTime date, IEnumerable<GoodReport> goods, MonthlyBudget budget)
        {
            if (goods == null)
                throw new ArgumentNullException(nameof(goods));

            Date = date;
            Goods = Array.AsReadOnly(goods.ToArray());
            Budget = budget ?? throw new ArgumentNullException(nameof(budget));
        }
    }
}
