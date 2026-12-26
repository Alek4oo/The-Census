using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// How the market finds the price of a good from demand and supply:
    ///   ratio  = demand / supply, at most 3
    ///   target = base price * ratio * ratio, from half to three times the base price
    ///   next   = a quarter of the way from the current price to the target
    /// The square makes the price react clearly: 10% more demand than supply raises the target by 21%.
    /// The quarter makes it move smoothly instead of jumping every month.
    /// Prices are in 1/100 gold. Whole numbers only, so the result is the same on every computer.
    /// </summary>
    public static class PriceFormula
    {
        private const int MaxPriceTimes = 3;
        private const int MaxRatioPerMille = 3000;
        private const int StepsToTarget = 4;

        /// <summary>The lowest price the market can reach. Never 0, because prices must stay positive.</summary>
        public static int MinPrice(int basePrice) => Math.Max(1, basePrice / 2);

        /// <summary>The highest price the market can reach.</summary>
        public static int MaxPrice(int basePrice) => basePrice * MaxPriceTimes;

        /// <summary>
        /// The price for the next month. Demand and supply can be in any unit, if it is the same for both.
        /// Because of rounding the price stops up to 3 hundredths before the target.
        /// </summary>
        public static int Next(int basePrice, int currentPrice, long demand, long supply)
        {
            if (basePrice <= 0)
                throw new ArgumentOutOfRangeException(nameof(basePrice), "Price must be positive.");
            if (currentPrice <= 0)
                throw new ArgumentOutOfRangeException(nameof(currentPrice), "Price must be positive.");
            if (demand < 0)
                throw new ArgumentOutOfRangeException(nameof(demand), "Demand must not be negative.");
            if (supply < 0)
                throw new ArgumentOutOfRangeException(nameof(supply), "Supply must not be negative.");

            var ratio = RatioPerMille(demand, supply);
            var target = basePrice * ratio * ratio / 1000000;
            target = Math.Max(MinPrice(basePrice), Math.Min(MaxPrice(basePrice), target));

            return (int)(currentPrice + (target - currentPrice) / StepsToTarget);
        }

        /// <summary>Demand divided by supply in 1/1000. long, so that the formula above cannot overflow.</summary>
        private static long RatioPerMille(long demand, long supply)
        {
            if (demand == 0)
                return 0; // nobody wants it, even if there is none of it
            if (supply == 0)
                return MaxRatioPerMille;
            return Math.Min(MaxRatioPerMille, demand * 1000 / supply);
        }
    }
}
