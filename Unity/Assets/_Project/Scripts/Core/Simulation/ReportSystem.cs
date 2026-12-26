using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The last thing that happens every month: writes down for the player what the market and the
    /// budget did. For now it copies the real numbers.
    /// </summary>
    public sealed class ReportSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            if (!world.TryGetCountry(WorldFactory.OttomanEmpireId, out var player))
                return;

            var previous = world.Knowledge.LatestEconomy;
            var goods = world.Market.Goods.Select(g => new GoodReport(g.Good,
                g.Supply / 1000, // the market counts in 1/1000 of a unit
                g.Need / 1000,
                g.Price,
                // Before the first report the price was the usual one.
                previous?.Goods.Single(p => p.Good == g.Good).Price ?? world.Economy.BasePrice(g.Good)));

            world.Knowledge.LatestEconomy = new EconomyReport(world.Clock.Date, goods, player.LastBudget);
        }
    }
}
