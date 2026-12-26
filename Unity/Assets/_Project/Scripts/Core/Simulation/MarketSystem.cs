using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month, after production, the market does this for each good:
    ///   1. adds up what the stations produced and what people need;
    ///   2. finds how much they want to buy at the current price, and adds the materials for construction;
    ///   3. shares what there is equally, and each group remembers how well its need was met;
    ///   4. sets the price for the next month.
    /// </summary>
    public sealed class MarketSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            foreach (var good in world.Market.Goods)
            {
                var basePrice = world.Economy.BasePrice(good.Good);

                good.Supply = Supply(world, good.Good);
                good.Need = Need(world, good.Good);
                var peopleDemand = PeopleDemand(good, basePrice);
                good.Demand = peopleDemand + good.ConstructionDemand;
                good.ConstructionDemand = 0;

                Share(world, good, peopleDemand);

                good.Price = PriceFormula.Next(basePrice, good.Price, good.Demand, good.Supply);
            }
        }

        private static long Supply(World world, Good good)
        {
            return world.Provinces
                .Where(p => world.Map.GetById(p.ProvinceId).Resource.ToGood() == good)
                .Sum(p => p.Station.LastOutput);
        }

        private static long Need(World world, Good good)
        {
            // Size * Need is already in 1/1000 of a unit. long, because the sum may not fit in an int.
            return world.Provinces
                .SelectMany(p => p.Groups)
                .Sum(g => (long)g.Size * world.Economy.Class(g.Class).Need(good));
        }

        /// <summary>
        /// Everybody must eat, so food is bought at any price. Of the other goods people buy less when
        /// they are expensive: at twice the usual price, half. Low prices do not make them buy more.
        /// </summary>
        private static long PeopleDemand(MarketGood good, int basePrice)
        {
            if (good.Good == Good.Food)
                return good.Need;
            return Math.Min(good.Need, good.Need * basePrice / good.Price);
        }

        /// <summary>Adds this month to the sums of each group: from 0 (got nothing) to 1000 (got everything).</summary>
        private static void Share(World world, MarketGood good, long peopleDemand)
        {
            // The same part for everyone: there is one market and nobody is served first, not even the builders.
            var bought = good.Supply >= good.Demand ? peopleDemand : good.Supply * peopleDemand / good.Demand;
            // If nobody needs anything, everybody has enough. This also avoids dividing by 0.
            var met = good.Need == 0 ? 1000 : (int)(bought * 1000 / good.Need);

            foreach (var group in world.Provinces.SelectMany(p => p.Groups))
            {
                switch (good.Good)
                {
                    case Good.Food:
                        group.FoodSum += met;
                        break;
                    case Good.Wood:
                        group.ComfortSum += met;
                        break;
                    // Stone does not affect people yet. Later it will matter for the loyalty of the elite.
                }
            }
        }
    }
}
