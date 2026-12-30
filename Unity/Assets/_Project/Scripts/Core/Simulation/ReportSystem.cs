using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The last thing that happens every month: each governor of the player sends a report to the capital, and the
    /// player gets a table of the whole economy. The output and the need in it come from the reports that have
    /// arrived. The prices and the gold are real: everybody sees the market and the player can count the treasury.
    /// </summary>
    public sealed class ReportSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            if (!world.TryGetCountry(WorldFactory.OttomanEmpireId, out var player))
                return;

            foreach (var province in world.Provinces.Where(p => p.OwnerId == player.Id))
                Send(world, province);

            var known = world.Knowledge.Reports.ToArray();
            var previous = world.Knowledge.LatestEconomy;
            var goods = world.Market.Goods.Select(g => new GoodReport(g.Good,
                Output(world, known, g.Good) / 1000, // the reports count in 1/1000 of a unit
                Need(world, known, g.Good) / 1000,
                g.Price,
                // Before the first report the price was the usual one.
                previous?.Goods.Single(p => p.Good == g.Good).Price ?? world.Economy.BasePrice(g.Good)));

            world.Knowledge.LatestEconomy = new EconomyReport(world.Clock.Date, goods, player.LastBudget);
        }

        private static long Output(World world, ProvinceReport[] reports, Good good)
        {
            return reports.Where(r => world.Map.GetById(r.ProvinceId).Resource.ToGood() == good)
                .Sum(r => r.Declaration.Output);
        }

        private static long Need(World world, ProvinceReport[] reports, Good good)
        {
            return reports.Sum(r => NeedFormula.Calculate(world.Economy, r.Declaration.GroupSizes, good));
        }

        private static void Send(World world, ProvinceState province)
        {
            var today = world.Clock.Date;
            var days = world.CourierRoutes.DaysFrom(province.ProvinceId);
            var report = new ProvinceReport(province.ProvinceId, ReportSource.Governor, today, today.AddDays(days),
                province.LastDeclaration, TaxFormula.Sent(world, province, province.LastDeclaration).Total);

            // The events of today have already happened, so an event for today would come tomorrow.
            if (days == 0)
                world.Knowledge.Receive(report);
            else
                world.Events.Schedule(world.Clock.DayNumber + days, new ReportArrived(report));
        }
    }
}
