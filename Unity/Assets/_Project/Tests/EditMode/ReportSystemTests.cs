using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ReportSystemTests
    {
        private static void AdvanceTo(GameSimulation simulation, int year, int month)
        {
            while (simulation.World.Clock.Date < new DateTime(year, month, 1))
                simulation.AdvanceDay();
        }

        [Test]
        public void BeforeTheFirstMonth_ThereIsNoReport()
        {
            var simulation = RealGame.Create(42);
            for (var i = 0; i < 30; i++)
                simulation.AdvanceDay(); // 31 January

            Assert.That(simulation.World.Knowledge.LatestEconomy, Is.Null);
        }

        [Test]
        public void FirstReport_HonestGovernors_HasTheNumbersOfTheMarket()
        {
            var simulation = RealGame.CreateHonest(42);
            AdvanceTo(simulation, 1768, 2);

            var report = simulation.World.Knowledge.LatestEconomy;
            var market = simulation.World.Market;
            Assert.That(report.Date, Is.EqualTo(new DateTime(1768, 2, 1)));
            Assert.That(report.Goods.Select(g => g.Good), Is.EqualTo(market.Goods.Select(g => g.Good)));
            Assert.That(report.Goods.Select(g => g.Output), Is.EqualTo(market.Goods.Select(g => g.Supply / 1000)));
            Assert.That(report.Goods.Select(g => g.Need), Is.EqualTo(market.Goods.Select(g => g.Need / 1000)));
            Assert.That(report.Goods.Select(g => g.Price), Is.EqualTo(market.Goods.Select(g => g.Price)));
            Assert.That(report.Goods.Select(g => g.PreviousPrice), Is.EqualTo(new[] { 100, 150, 300 }));
        }

        /// <summary>
        /// What the player sees is smaller than the truth, but the price stays real and tells on them.
        /// </summary>
        [Test]
        public void FirstReport_WithLiars_ShowsLessThanTheMarket([Range(1, 20)] int seed)
        {
            var simulation = RealGame.Create((ulong)seed);
            AdvanceTo(simulation, 1768, 2);

            var report = simulation.World.Knowledge.LatestEconomy;
            foreach (var good in report.Goods)
            {
                var market = simulation.World.Market[good.Good];
                Assert.That(good.Output, Is.LessThanOrEqualTo(market.Supply / 1000), good.Good.ToString());
                Assert.That(good.Need, Is.LessThan(market.Need / 1000), good.Good.ToString());
                Assert.That(good.Price, Is.EqualTo(market.Price), good.Good.ToString());
            }
            Assert.That(report.Goods[0].Output, Is.LessThan(simulation.World.Market[Good.Food].Supply / 1000));
        }

        [Test]
        public void Report_IsTheSumOfTheReportsThatHaveArrived()
        {
            var simulation = RealGame.Create(42);
            AdvanceTo(simulation, 1770, 6);
            var world = simulation.World;
            var reports = world.Provinces.Select(p => world.Knowledge.GetReport(p.ProvinceId)).ToArray();
            Assert.That(reports.Select(r => r.WrittenOn).Distinct().Count(), Is.GreaterThan(1),
                "far provinces must be in the table with older numbers");

            foreach (var good in world.Knowledge.LatestEconomy.Goods)
            {
                var output = reports.Where(r => world.Map.GetById(r.ProvinceId).Resource.ToGood() == good.Good)
                    .Sum(r => r.Declaration.Output);
                var need = reports.Sum(r => r.Declaration.GroupSizes
                    .Select((size, i) => (long)size * world.Economy.Class((SocialClass)i).Need(good.Good)).Sum());
                Assert.That(good.Output, Is.EqualTo(output / 1000), good.Good.ToString());
                Assert.That(good.Need, Is.EqualTo(need / 1000), good.Good.ToString());
            }
        }

        [Test]
        public void Report_HasTheBudgetOfTheSameMonth()
        {
            var simulation = RealGame.Create(42);
            AdvanceTo(simulation, 1768, 2);

            var budget = simulation.World.Knowledge.LatestEconomy.Budget;
            Assert.That(budget.Balance, Is.EqualTo(simulation.World.Countries[0].Treasury - 1000));
        }

        [Test]
        public void SecondReport_RemembersThePriceOfTheFirst()
        {
            var simulation = RealGame.Create(42);
            AdvanceTo(simulation, 1768, 2);
            var first = simulation.World.Knowledge.LatestEconomy;
            AdvanceTo(simulation, 1768, 3);
            var second = simulation.World.Knowledge.LatestEconomy;

            Assert.That(second.Goods.Select(g => g.PreviousPrice), Is.EqualTo(first.Goods.Select(g => g.Price)));
        }

        [Test]
        public void OldReport_DoesNotChangeWhenTheNextOneComes()
        {
            var simulation = RealGame.Create(42);
            AdvanceTo(simulation, 1768, 2);
            var first = simulation.World.Knowledge.LatestEconomy;
            var stonePrice = first.Goods[2].Price;
            AdvanceTo(simulation, 1768, 3);

            Assert.That(simulation.World.Knowledge.LatestEconomy, Is.Not.SameAs(first));
            Assert.That(simulation.World.Market[Good.Stone].Price, Is.Not.EqualTo(stonePrice));
            Assert.That(first.Goods[2].Price, Is.EqualTo(stonePrice));
            Assert.That(first.Date, Is.EqualTo(new DateTime(1768, 2, 1)));
        }

        [TestCase(3630, 3563, 67)]
        [TestCase(1080, 1085, -5)]
        public void Balance_IsOutputMinusNeed(long output, long need, long expected)
        {
            Assert.That(new GoodReport(Good.Food, output, need, 100, 100).Balance, Is.EqualTo(expected));
        }

        [Test]
        public void Treasury_IsAlwaysTheRealOne()
        {
            var world = RealGame.Create(42).World;
            world.Countries[0].Treasury = 777;

            Assert.That(world.Knowledge.Treasury, Is.EqualTo(777));
        }
    }
}
