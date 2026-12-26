using System;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// One good on the market: its price and the numbers of the last month. Amounts are in 1/1000 of a unit.
    /// These are the REAL values. The UI must not show them.
    /// </summary>
    public sealed class MarketGood
    {
        public Good Good { get; }

        /// <summary>Price of one unit in 1/100 gold. Taxes use it this month and buyers next month.</summary>
        public int Price { get; internal set; }

        /// <summary>How much all stations produced.</summary>
        public long Supply { get; internal set; }

        /// <summary>How much people would use if it cost the usual price.</summary>
        public long Need { get; internal set; }

        /// <summary>
        /// How much was wanted at the current price: what people could afford of their need,
        /// and the materials for construction.
        /// </summary>
        public long Demand { get; internal set; }

        /// <summary>Materials ordered for construction, waiting for the next market day. Then 0 again.</summary>
        public long ConstructionDemand { get; internal set; }

        public MarketGood(Good good, int price)
        {
            if (!Enum.IsDefined(typeof(Good), good))
                throw new ArgumentOutOfRangeException(nameof(good), $"Unknown good {good}.");
            if (price <= 0)
                throw new ArgumentOutOfRangeException(nameof(price), "Price must be positive.");

            Good = good;
            Price = price;
        }
    }
}
