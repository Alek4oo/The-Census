using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class HarvestSystemTests
    {
        private const int ProvinceCount = 30;

        private static World NewWorld(ulong seed, ResourceType resource = ResourceType.Grain)
        {
            var provinces = Enumerable.Range(1, ProvinceCount).Select(id =>
                new Province(id, "p" + id, "P" + id, id, resource, id == 1, new int[0]));
            return WorldFactory.CreateNew(new ProvinceRegistry(provinces), TestEconomy.Create(),
                TestGovernors.CreateFor(ProvinceCount), seed);
        }

        /// <summary>The yield of every province for this many years, one row per year.</summary>
        private static List<int[]> Yields(World world, int years)
        {
            var system = new HarvestSystem();
            var result = new List<int[]>();
            for (var i = 0; i < years; i++)
            {
                system.Tick(world);
                result.Add(world.Provinces.Select(p => p.YieldPerMille).ToArray());
            }
            return result;
        }

        [Test]
        public void NewGame_StartsWithANormalYear()
        {
            Assert.That(NewWorld(42).Provinces.Select(p => p.YieldPerMille), Is.All.EqualTo(1000));
        }

        [Test]
        public void Tick_Food_StaysInRange_AndDoesNotAddUpOverTheYears()
        {
            Assert.That(Yields(NewWorld(42), 200).SelectMany(year => year), Is.All.InRange(820, 1180));
        }

        [TestCase(ResourceType.Wood)]
        [TestCase(ResourceType.Stone)]
        [TestCase(ResourceType.Gold)]
        public void Tick_OtherResources_HaveOnlyLocalLuck(ResourceType resource)
        {
            var years = Yields(NewWorld(42, resource), 200);

            // The whole range is used, but never left because of the weather.
            Assert.That(years.Min(year => year.Min()), Is.EqualTo(900));
            Assert.That(years.Max(year => year.Max()), Is.EqualTo(1100));
            // The luck of 30 provinces cancels out. With the weather some years would be below 950.
            Assert.That(years.Select(year => year.Average()), Is.All.InRange(950, 1050));
        }

        [Test]
        public void Tick_ProvincesDiffer()
        {
            Assert.That(Yields(NewWorld(42), 1).Single().Distinct().Count(), Is.GreaterThan(1));
        }

        [Test]
        public void Tick_Food_SomeYearsAreBadForTheWholeEmpire()
        {
            // Local luck alone would keep the average of 30 provinces close to 1000.
            var averages = Yields(NewWorld(42), 100).Select(year => year.Average()).ToArray();

            Assert.That(averages.Min(), Is.LessThan(950));
            Assert.That(averages.Max(), Is.GreaterThan(1050));
        }
    }
}
