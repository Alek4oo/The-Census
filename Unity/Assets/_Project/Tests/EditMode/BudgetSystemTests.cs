using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class BudgetSystemTests
    {
        /// <summary>One province with 10000 people and a station of level 2, which has produced 100 units.</summary>
        private static World OneProvince(ResourceType resource, TaxLevel taxLevel = TaxLevel.Normal)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, resource, true, new int[0], 10000, 2)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), 42);
            world.Provinces[0].Station.LastOutput = 100000;
            world.Provinces[0].TaxLevel = taxLevel;
            return world;
        }

        private static MonthlyBudget Tick(World world)
        {
            new DeclarationSystem().Tick(world); // everybody is honest here
            new BudgetSystem().Tick(world);
            return world.Countries[0].LastBudget;
        }

        [Test]
        public void Tick_OneProvince_FillsEveryLine()
        {
            var budget = Tick(OneProvince(ResourceType.Wood));

            Assert.That(budget.ProductionTax, Is.EqualTo(15)); // 100 wood * 1.50 gold * 10%
            Assert.That(budget.HeadTax, Is.EqualTo(11)); // 8 + 2.1 + 1.6 = 11.7, rounded down
            Assert.That(budget.GoldMines, Is.EqualTo(0));
            Assert.That(budget.Salaries, Is.EqualTo(10));
            Assert.That(budget.StationUpkeep, Is.EqualTo(8));
            Assert.That(budget.CourtAndArmy, Is.EqualTo(500));
            Assert.That(budget.Balance, Is.EqualTo(15 + 11 - 10 - 8 - 500));
        }

        [TestCase(TaxLevel.Low, 7, 5)] // half of 15 and of 11.7
        [TestCase(TaxLevel.High, 22, 17)] // one and a half times as much
        public void Tick_TaxLevel_ChangesBothTaxes(TaxLevel level, int productionTax, int headTax)
        {
            var budget = Tick(OneProvince(ResourceType.Wood, level));

            Assert.That(budget.ProductionTax, Is.EqualTo(productionTax));
            Assert.That(budget.HeadTax, Is.EqualTo(headTax));
        }

        [Test]
        public void Tick_HigherPrice_BringsMoreTax()
        {
            var world = OneProvince(ResourceType.Wood);
            world.Market[Good.Wood].Price = 300;

            Assert.That(Tick(world).ProductionTax, Is.EqualTo(30));
        }

        [TestCase(TaxLevel.Low)]
        [TestCase(TaxLevel.High)]
        public void Tick_GoldMine_GivesAllItsGoldAtAnyTaxLevel(TaxLevel level)
        {
            var budget = Tick(OneProvince(ResourceType.Gold, level));

            Assert.That(budget.GoldMines, Is.EqualTo(100));
            Assert.That(budget.ProductionTax, Is.EqualTo(0));
        }

        [Test]
        public void Tick_EveryMonth_ChangesTheTreasuryByTheBalance()
        {
            var world = OneProvince(ResourceType.Wood);
            var first = Tick(world).Balance;
            var second = Tick(world).Balance;

            Assert.That(world.Countries[0].Treasury, Is.EqualTo(1000 + first + second));
        }

        [Test]
        public void Tick_NobodyHasDeclared_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new BudgetSystem().Tick(OneProvince(ResourceType.Wood)));
        }

        [Test]
        public void Tick_NotEnoughGold_TreasuryGoesBelowZero()
        {
            var world = OneProvince(ResourceType.Wood);
            world.Countries[0].Treasury = 0;
            Tick(world);

            Assert.That(world.Countries[0].Treasury, Is.LessThan(0));
        }

        [Test]
        public void Tick_AddsUpTheProvincesBeforeRounding()
        {
            // Each of the two provinces pays 11.7 gold: together 23.4, but rounded one by one only 22.
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }, 10000, 1),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 }, 10000, 1)
            });

            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), 42);
            Assert.That(Tick(world).HeadTax, Is.EqualTo(23));
        }

        [Test]
        public void Tick_TwoCountries_EachIsTaxedOnlyInItsOwnProvinces()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 })
            });
            var world = new World(map, TestEconomy.Create(), TestGovernors.Create(),
                new SimClock(new DateTime(1768, 1, 1)),
                new DeterministicRandom(1), new[] { new Country(1, "a", 0), new Country(2, "b", 0) },
                new[] { TestEconomy.Province(1, 1, 10000), TestEconomy.Province(2, 2, 20000) });
            Tick(world);

            Assert.That(world.Countries.Select(c => c.LastBudget.HeadTax), Is.EqualTo(new[] { 11, 23 }));
            Assert.That(world.Countries.Select(c => c.LastBudget.Salaries), Is.EqualTo(new[] { 10, 10 }));
        }

        /// <summary>
        /// With honest governors the first month of the real game brings a small profit. If you change the balance
        /// on purpose, change the numbers here too.
        /// </summary>
        [Test]
        public void RealData_FirstMonth_HonestGovernors_BringsASmallProfit()
        {
            var simulation = RealGame.CreateHonest(42);

            while (simulation.World.Clock.Date.Month == 1)
                simulation.AdvanceDay();

            var budget = simulation.World.Countries[0].LastBudget;
            Assert.That(budget.ProductionTax, Is.EqualTo(633).Within(2));
            Assert.That(budget.HeadTax, Is.EqualTo(409).Within(2));
            Assert.That(budget.GoldMines, Is.EqualTo(120).Within(2));
            Assert.That(budget.Salaries, Is.EqualTo(330));
            Assert.That(budget.StationUpkeep, Is.EqualTo(256));
            Assert.That(budget.CourtAndArmy, Is.EqualTo(400));
            Assert.That(simulation.World.Countries[0].Treasury, Is.EqualTo(1000 + budget.Balance));
        }
    }
}
