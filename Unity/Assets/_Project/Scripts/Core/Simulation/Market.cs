using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>The market. There is one for the whole empire. What buyers pay in a
    /// province also depends on the transport, see LocalPrices.</summary>
    public sealed class Market
    {
        /// <summary>One entry for each good, always in the order of the Good enum.</summary>
        public IReadOnlyList<MarketGood> Goods { get; }

        /// <summary>A market at the start of the game: usual prices, nothing sold yet.</summary>
        public Market(EconomyConfig economy)
        {
            if (economy == null)
                throw new ArgumentNullException(nameof(economy));

            Goods = Array.AsReadOnly(Enum.GetValues(typeof(Good)).Cast<Good>()
                .Select(g => new MarketGood(g, economy.BasePrice(g)))
                .ToArray());
        }

        public MarketGood this[Good good] => Goods.Single(g => g.Good == good);
    }
}
