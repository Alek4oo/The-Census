using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class LocalPricesTests
    {
        /// <summary>Six provinces in a line, each next to the one before it. Wood is cut only in the first.</summary>
        private static ProvinceRegistry Line()
        {
            return new ProvinceRegistry(Enumerable.Range(1, 6).Select(id => new Province(id, "p" + id, "P" + id, id,
                id == 1 ? ResourceType.Wood : ResourceType.Grain, id == 1,
                new[] { id - 1, id + 1 }.Where(n => n >= 1 && n <= 6).ToArray())));
        }

        /// <summary>The usual test economy, but here the distance matters.</summary>
        private static EconomyConfig Economy()
        {
            return EconomyLoader.Load(TestEconomy.Json.Replace("[1000]", "[800, 1000, 1100, 1200]"));
        }

        [Test]
        public void Of_GrowsWithTheDistanceToTheProducer()
        {
            var prices = new LocalPrices(Line(), Economy());

            // Beyond the last number in the list the price does not grow any more.
            Assert.That(Enumerable.Range(1, 6).Select(id => prices.Of(id, Good.Wood, 150)),
                Is.EqualTo(new[] { 120, 150, 165, 180, 180, 180 }));
        }

        [Test]
        public void Of_TwoProducers_TheNearerOneCounts()
        {
            // Grain is produced in provinces 2 to 6, so province 1 is only one border away.
            Assert.That(new LocalPrices(Line(), Economy()).Of(1, Good.Food, 100), Is.EqualTo(100));
        }

        [Test]
        public void Of_NobodyProducesIt_IsTheHighestPrice()
        {
            Assert.That(new LocalPrices(Line(), Economy()).Of(1, Good.Stone, 300), Is.EqualTo(360));
        }

        [Test]
        public void Of_IsNeverZero()
        {
            Assert.That(new LocalPrices(Line(), Economy()).Of(1, Good.Wood, 1), Is.EqualTo(1));
        }

        [Test]
        public void Market_PeopleFarFromTheForest_BuyLessWood()
        {
            var world = WorldFactory.CreateNew(Line(), Economy(), TestGovernors.Create(), 42);
            world.Provinces[0].Station.LastOutput = 10000000; // enough for everybody
            new MarketSystem().Tick(world);

            var comfort = world.Provinces.Select(p => p.Groups[0].ComfortSum).ToArray();
            Assert.That(comfort[0], Is.EqualTo(1000)); // cheap wood: all they need, but not more
            Assert.That(comfort[1], Is.EqualTo(1000));
            Assert.That(comfort[2], Is.EqualTo(909)); // 1000 / 1.1
            Assert.That(comfort[3], Is.EqualTo(833)); // 1000 / 1.2
        }

        [Test]
        public void Market_FoodIsBoughtEverywhere_EvenWhenItIsExpensive()
        {
            var world = WorldFactory.CreateNew(Line(), Economy(), TestGovernors.Create(), 42);
            foreach (var province in world.Provinces)
                province.Station.LastOutput = 10000000;
            new MarketSystem().Tick(world);

            Assert.That(world.Provinces.Select(p => p.Groups[0].FoodSum), Is.All.EqualTo(1000));
        }

        [Test]
        public void Knowledge_ShowsLocalPricesOnlyAfterTheFirstReport()
        {
            var simulation = GameSimulation.CreateNew(Line(), Economy(), TestGovernors.Create(), 42);
            var knowledge = simulation.World.Knowledge;
            Assert.That(knowledge.GetLocalPrice(3, Good.Wood), Is.Null);

            for (var i = 0; i < 31; i++)
                simulation.AdvanceDay(); // 1 February

            var marketPrice = knowledge.LatestEconomy.Goods[1].Price;
            Assert.That(knowledge.GetLocalPrice(3, Good.Wood), Is.EqualTo(marketPrice * 1100 / 1000));
        }

        [Test]
        public void Upgrade_IsCheaperNearTheMaterials()
        {
            var world = WorldFactory.CreateNew(Line(), Economy(), TestGovernors.Create(), 42);

            // Level 1: 100 gold + 40 wood * 1.20 or 1.80 + 20 stone * 3.60 (nobody produces stone here).
            Assert.That(UpgradeStationCommand.Cost(world, world.Provinces[0]), Is.EqualTo(220));
            Assert.That(UpgradeStationCommand.Cost(world, world.Provinces[5]), Is.EqualTo(244));
        }
    }
}
