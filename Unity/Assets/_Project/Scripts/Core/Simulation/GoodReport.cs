using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// One line of the monthly report: a good and what happened with it. Never changes.
    /// The output and the need are what the governors say, the prices are real. So a low price of a good that
    /// seems to be missing is a sign that somebody lies.
    /// </summary>
    public sealed class GoodReport
    {
        public Good Good { get; }

        /// <summary>Whole units produced in one month, by the reports of the governors.</summary>
        public long Output { get; }

        /// <summary>Whole units that the reported people need in one month.</summary>
        public long Need { get; }

        /// <summary>Market price of one unit in 1/100 gold.</summary>
        public int Price { get; }

        /// <summary>The price in the month before, in 1/100 gold.</summary>
        public int PreviousPrice { get; }

        /// <summary>How much was left over, or how much was missing if it is negative.</summary>
        public long Balance => Output - Need;

        public GoodReport(Good good, long output, long need, int price, int previousPrice)
        {
            Good = good;
            Output = output;
            Need = need;
            Price = price;
            PreviousPrice = previousPrice;
        }
    }
}
