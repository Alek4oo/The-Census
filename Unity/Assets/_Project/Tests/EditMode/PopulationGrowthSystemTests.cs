using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class PopulationGrowthSystemTests
    {
        /// <summary>
        /// A world with one province of 10000 people: 8000 peasants, 1400 craftsmen, 400 merchants and 200 elite.
        /// Every month of the year was the same: food and comfort are from 0 (nothing) to 1000 (all needs met).
        /// </summary>
        private static World AfterOneYear(int food, int comfort, ulong seed = 42)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new int[0], 10000, 1)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), seed);
            foreach (var group in world.Provinces[0].Groups)
            {
                group.FoodSum = food * 12;
                group.ComfortSum = comfort * 12;
            }
            return world;
        }

        private static void Tick(World world) => new PopulationGrowthSystem().Tick(world);

        [TestCase(1000, 1000, 8)]
        [TestCase(1000, 0, 4)]
        [TestCase(960, 1000, 0)] // here the population stops growing
        [TestCase(500, 1000, -92)]
        [TestCase(0, 0, -196)]
        public void GrowthPerMille_DependsOnFoodAndComfort(int food, int comfort, int expected)
        {
            Assert.That(PopulationGrowthSystem.GrowthPerMille(food, comfort), Is.EqualTo(expected));
        }

        [Test]
        public void Tick_AllNeedsMet_GroupGrows()
        {
            var world = AfterOneYear(1000, 1000);
            Tick(world);

            Assert.That(world.Provinces[0].Groups[0].Size, Is.InRange(8064, 8065)); // +0.8%
        }

        [Test]
        public void Tick_HalfOfTheFood_GroupShrinks()
        {
            var world = AfterOneYear(500, 1000);
            Tick(world);

            Assert.That(world.Provinces[0].Groups[0].Size, Is.InRange(7264, 7265)); // -9.2%
        }

        [Test]
        public void Tick_StartsTheNewYearFromZero()
        {
            var world = AfterOneYear(1000, 1000);
            Tick(world);

            Assert.That(world.Provinces[0].Groups.Select(g => g.FoodSum), Is.All.EqualTo(0));
            Assert.That(world.Provinces[0].Groups.Select(g => g.ComfortSum), Is.All.EqualTo(0));
        }

        [Test]
        public void Tick_EmptyGroup_StaysEmpty()
        {
            var world = AfterOneYear(1000, 1000);
            world.Provinces[0].Groups[0].Size = 0;
            Tick(world);

            Assert.That(world.Provinces[0].Groups[0].Size, Is.EqualTo(0));
        }

        [Test]
        public void Tick_SmallGroup_GrowsSometimes()
        {
            var sizes = Enumerable.Range(1, 20).Select(seed =>
            {
                var world = AfterOneYear(1000, 1000, (ulong)seed);
                world.Provinces[0].Groups[3].Size = 80;
                Tick(world);
                return world.Provinces[0].Groups[3].Size;
            }).ToArray();

            // 80 * 1.008 = 80.64, so it becomes 81 in some games and stays 80 in others.
            Assert.That(sizes, Is.All.InRange(80, 81));
            Assert.That(sizes, Has.Some.EqualTo(80));
            Assert.That(sizes, Has.Some.EqualTo(81));
        }
    }
}
