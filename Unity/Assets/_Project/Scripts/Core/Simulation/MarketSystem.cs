using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month, after production, the market does this for each good:
    ///   1. adds up what the stations produced and what people need;
    ///   2. finds how much they want to buy at the price in their province, and adds the materials for construction;
    ///   3. shares what there is, and each group remembers how well its need was met;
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
                // One number for each province, in the order of world.Provinces.
                var needs = world.Provinces.Select(p => Need(world, p, good.Good)).ToArray();
                var demands = world.Provinces.Select((p, i) => PeopleDemand(world, p, good, needs[i])).ToArray();
                good.Need = needs.Sum();
                good.Demand = demands.Sum() + good.ConstructionDemand;
                good.ConstructionDemand = 0;

                for (var i = 0; i < world.Provinces.Count; i++)
                    AddToSums(world.Provinces[i], good.Good, MetPerMille(good, needs[i], demands[i]));

                good.Price = PriceFormula.Next(basePrice, good.Price, good.Demand, good.Supply);
            }
        }

        private static long Supply(World world, Good good)
        {
            return world.Provinces
                .Where(p => world.Map.GetById(p.ProvinceId).Resource.ToGood() == good)
                .Sum(p => p.Station.LastOutput);
        }

        /// <summary>What the people of one province need.</summary>
        private static long Need(World world, ProvinceState province, Good good)
        {
            // Size * Need is already in 1/1000 of a unit. long, because the sum may not fit in an int.
            return province.Groups.Sum(g => (long)g.Size * world.Economy.Class(g.Class).Need(good));
        }

        /// <summary>
        /// How much of their need the people of one province want to buy. Everybody must eat, so food is bought
        /// at any price. Of the other goods people buy less when they are expensive in their province: at twice
        /// the usual price, half. Low prices do not make them buy more.
        /// </summary>
        private static long PeopleDemand(World world, ProvinceState province, MarketGood good, long need)
        {
            if (good.Good == Good.Food)
                return need;

            var localPrice = world.LocalPrices.Of(province.ProvinceId, good.Good, good.Price);
            return Math.Min(need, need * world.Economy.BasePrice(good.Good) / localPrice);
        }

        /// <summary>How much of its need a province got this month: from 0 (nothing) to 1000 (everything).</summary>
        private static int MetPerMille(MarketGood good, long need, long demand)
        {
            // If nobody needs anything, everybody has enough. This also avoids dividing by 0.
            if (need == 0)
                return 1000;

            // When there is not enough, everyone gets the same part of what they wanted to buy.
            // Nobody is served first, not even the builders.
            var bought = good.Supply >= good.Demand ? demand : good.Supply * demand / good.Demand;
            return (int)(bought * 1000 / need);
        }

        private static void AddToSums(ProvinceState province, Good good, int met)
        {
            foreach (var group in province.Groups)
            {
                switch (good)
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
