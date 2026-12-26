using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    public class MarketSystemTests
    {
        // What the 10000 people of the test province need per month, in 1/1000 of a unit:
        // 8000 peasants, 1400 craftsmen, 400 merchants and 200 elite.
        private const long FoodNeed = 80000 + 14000 + 4800 + 3000;
        private const long WoodNeed = 24000 + 4200 + 1600 + 1200;
        private const long StoneNeed = 7000 + 4000;

        /// <summary>A world with one province, which has produced this much last month.</summary>
        private static World OneProvince(ResourceType resource, long output)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, resource, true, new int[0], 10000, 1)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), 42);
            world.Provinces[0].Station.LastOutput = output;
            return world;
        }

        private static void Tick(World world) => new MarketSystem().Tick(world);

        [Test]
        public void NewMarket_StartsWithTheBasePrices()
        {
            var goods = OneProvince(ResourceType.Grain, 0).Market.Goods;

            Assert.That(goods.Select(g => g.Good), Is.EqualTo(new[] { Good.Food, Good.Wood, Good.Stone }));
            Assert.That(goods.Select(g => g.Price), Is.EqualTo(new[] { 100, 150, 300 }));
        }

        [Test]
        public void Tick_AddsUpTheNeedsOfAllGroups()
        {
            var world = OneProvince(ResourceType.Grain, 0);
            Tick(world);

            Assert.That(world.Market.Goods.Select(g => g.Need), Is.EqualTo(new[] { FoodNeed, WoodNeed, StoneNeed }));
        }

        [Test]
        public void Tick_SupplyEqualsDemand_MeetsAllNeedsAndKeepsThePrice()
        {
            var world = OneProvince(ResourceType.Grain, FoodNeed);
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(1000));
            Assert.That(world.Market[Good.Food].Price, Is.EqualTo(100));
        }

        [Test]
        public void Tick_HalfOfTheFood_IsSharedEquallyAndRaisesThePrice()
        {
            var world = OneProvince(ResourceType.Grain, FoodNeed / 2);
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(500));
            Assert.That(world.Market[Good.Food].Price, Is.EqualTo(150)); // target 300, a quarter of the way
        }

        [Test]
        public void Tick_TooMuchFood_MeetsNoMoreThanAllNeedsAndLowersThePrice()
        {
            var world = OneProvince(ResourceType.Grain, FoodNeed * 2);
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(1000));
            Assert.That(world.Market[Good.Food].Price, Is.LessThan(100));
        }

        [Test]
        public void Tick_WoodTwiceAsExpensive_PeopleBuyHalf()
        {
            var world = OneProvince(ResourceType.Wood, WoodNeed);
            world.Market[Good.Wood].Price = 300;
            Tick(world);

            // There is enough wood for everybody, but they cannot afford it.
            Assert.That(world.Market[Good.Wood].Demand, Is.EqualTo(WoodNeed / 2));
            Assert.That(world.Provinces[0].Groups.Select(g => g.ComfortSum), Is.All.EqualTo(500));
        }

        [Test]
        public void Tick_WoodCheaperThanUsual_PeopleDoNotBuyMoreThanTheyNeed()
        {
            var world = OneProvince(ResourceType.Wood, WoodNeed);
            world.Market[Good.Wood].Price = 75;
            Tick(world);

            Assert.That(world.Market[Good.Wood].Demand, Is.EqualTo(WoodNeed));
        }

        [Test]
        public void Tick_Construction_LeavesLessForPeopleAndRaisesThePrice()
        {
            // The builders want as much wood as the people, but there is only enough for one of them.
            var world = OneProvince(ResourceType.Wood, WoodNeed);
            world.Market[Good.Wood].ConstructionDemand = WoodNeed;
            Tick(world);

            Assert.That(world.Market[Good.Wood].Demand, Is.EqualTo(WoodNeed * 2));
            Assert.That(world.Market[Good.Wood].ConstructionDemand, Is.EqualTo(0));
            Assert.That(world.Provinces[0].Groups.Select(g => g.ComfortSum), Is.All.EqualTo(500));
            Assert.That(world.Market[Good.Wood].Price, Is.GreaterThan(150));
        }

        [Test]
        public void Tick_FoodTwiceAsExpensive_PeopleStillBuyAll()
        {
            var world = OneProvince(ResourceType.Grain, FoodNeed);
            world.Market[Good.Food].Price = 200;
            Tick(world);

            Assert.That(world.Market[Good.Food].Demand, Is.EqualTo(FoodNeed));
        }

        [Test]
        public void Tick_EveryMonth_AddsToTheSumOfTheYear()
        {
            var world = OneProvince(ResourceType.Grain, FoodNeed);
            Tick(world);
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(2000));
        }

        [Test]
        public void Tick_NobodyLeft_CountsAsAllNeedsMet()
        {
            var world = OneProvince(ResourceType.Grain, 0);
            foreach (var group in world.Provinces[0].Groups)
                group.Size = 0;
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(1000));
        }

        [Test]
        public void Tick_GoldMine_SellsNothing()
        {
            var world = OneProvince(ResourceType.Gold, 60000);
            Tick(world);

            Assert.That(world.Market.Goods.Select(g => g.Supply), Is.All.EqualTo(0));
        }

        /// <summary>
        /// The first month of the real game: a little more food than needed. If you change the balance
        /// on purpose, change the numbers here too.
        /// </summary>
        [Test]
        public void RealData_FirstMonth_HasJustEnoughFood()
        {
            var data = Path.Combine(Application.streamingAssetsPath, "Data");
            var simulation = GameSimulation.CreateNew(
                ProvinceLoader.Load(File.ReadAllText(Path.Combine(data, "provinces.json"))),
                EconomyLoader.Load(File.ReadAllText(Path.Combine(data, "economy.json"))), 42);

            while (simulation.World.Clock.Date.Month == 1)
                simulation.AdvanceDay();

            var food = simulation.World.Market[Good.Food];
            Assert.That(food.Supply / 1000, Is.EqualTo(3630).Within(1));
            Assert.That(food.Need / 1000, Is.EqualTo(3563).Within(1));
        }
    }
}
