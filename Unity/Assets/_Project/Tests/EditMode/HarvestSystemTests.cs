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

        private static World NewWorld(ulong seed)
        {
            var provinces = Enumerable.Range(1, ProvinceCount).Select(id =>
                new Province(id, "p" + id, "P" + id, id, ResourceType.Grain, id == 1, new int[0]));
            return WorldFactory.CreateNew(new ProvinceRegistry(provinces), TestEconomy.Create(),
                TestGovernors.CreateFor(ProvinceCount), seed);
        }

        /// <summary>The harvest of every province for this many years, one row per year.</summary>
        private static List<int[]> Harvests(World world, int years)
        {
            var system = new HarvestSystem();
            var result = new List<int[]>();
            for (var i = 0; i < years; i++)
            {
                system.Tick(world);
                result.Add(world.Provinces.Select(p => p.HarvestPerMille).ToArray());
            }
            return result;
        }

        [Test]
        public void NewGame_StartsWithANormalHarvest()
        {
            Assert.That(NewWorld(42).Provinces.Select(p => p.HarvestPerMille), Is.All.EqualTo(1000));
        }

        [Test]
        public void Tick_StaysInRange_AndDoesNotAddUpOverTheYears()
        {
            Assert.That(Harvests(NewWorld(42), 200).SelectMany(year => year), Is.All.InRange(820, 1180));
        }

        [Test]
        public void Tick_ProvincesDiffer()
        {
            Assert.That(Harvests(NewWorld(42), 1).Single().Distinct().Count(), Is.GreaterThan(1));
        }

        [Test]
        public void Tick_SomeYearsAreBadForTheWholeEmpire()
        {
            // Local luck alone would keep the average of 30 provinces close to 1000.
            var averages = Harvests(NewWorld(42), 100).Select(year => year.Average()).ToArray();

            Assert.That(averages.Min(), Is.LessThan(950));
            Assert.That(averages.Max(), Is.GreaterThan(1050));
        }
    }
}
