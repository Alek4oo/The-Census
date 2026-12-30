using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class ProductionSystemTests
    {
        /// <summary>A world with one province, so each test can choose its numbers.</summary>
        private static World OneProvince(ResourceType resource, int population, int stationLevel)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, resource, true, new int[0], population, stationLevel)
            });
            return WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), 42);
        }

        /// <summary>The output of one month, in 1/1000 of a unit.</summary>
        private static long Produce(World world)
        {
            new ProductionSystem().Tick(world);
            return world.Provinces[0].Station.LastOutput;
        }

        [Test]
        public void Tick_EnoughPeople_FillsAllJobs()
        {
            // Level 2 has 3000 jobs: 3000 * 58 = 174 grain.
            Assert.That(Produce(OneProvince(ResourceType.Grain, 10000, 2)), Is.EqualTo(174000));
        }

        [Test]
        public void Tick_TooFewPeople_LeavesJobsEmpty()
        {
            // 4000 peasants and 700 craftsmen give 2350 workers for 3000 jobs.
            Assert.That(Produce(OneProvince(ResourceType.Grain, 5000, 2)), Is.EqualTo(2350 * 58));
        }

        [Test]
        public void Tick_HigherLevel_ProducesMoreOnlyWithPeopleForIt()
        {
            Assert.That(Produce(OneProvince(ResourceType.Wood, 20000, 3)),
                Is.GreaterThan(Produce(OneProvince(ResourceType.Wood, 20000, 2))));
            Assert.That(Produce(OneProvince(ResourceType.Wood, 5000, 3)),
                Is.EqualTo(Produce(OneProvince(ResourceType.Wood, 5000, 2))));
        }

        [TestCase(ResourceType.Grain, 156600)]
        [TestCase(ResourceType.Meat, 140400)]
        [TestCase(ResourceType.Fish, 140400)]
        [TestCase(ResourceType.Wood, 162000)]
        [TestCase(ResourceType.Stone, 121500)]
        [TestCase(ResourceType.Gold, 108000)]
        public void Tick_BadYear_LowersEveryResource(ResourceType resource, long expected)
        {
            var world = OneProvince(resource, 10000, 2);
            world.Provinces[0].YieldPerMille = 900;

            Assert.That(Produce(world), Is.EqualTo(expected));
        }

        [Test]
        public void Tick_NobodyLeft_ProducesNothing()
        {
            var world = OneProvince(ResourceType.Grain, 10000, 2);
            foreach (var group in world.Provinces[0].Groups)
                group.Size = 0;

            Assert.That(Produce(world), Is.EqualTo(0));
        }

        [Test]
        public void ToGood_KnowsEveryResource_AndOnlyGoldIsNotSold()
        {
            var notSold = Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Where(r => r.ToGood() == null);

            Assert.That(notSold, Is.EqualTo(new[] { ResourceType.Gold }));
        }

        [TestCase(0)]
        [TestCase(6)]
        public void Station_InvalidLevel_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Station(level));
        }
    }
}
