using System;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>The governors and the hidden truth with which a new game starts.</summary>
    public class GovernorTests
    {
        private static World NewWorld(int seed) => RealGame.Create((ulong)seed).World;

        private static object[] Describe(World world)
        {
            return world.Provinces.Select(p => (object)(p.Population, p.Governor.NameIndex, p.Governor.Honesty,
                p.Governor.Loyalty)).ToArray();
        }

        [Test]
        public void CreateNew_SameSeed_GivesTheSameTruth()
        {
            Assert.That(Describe(NewWorld(42)), Is.EqualTo(Describe(NewWorld(42))));
        }

        [Test]
        public void CreateNew_OtherSeed_GivesAnotherTruth()
        {
            var first = NewWorld(42).Provinces;
            var second = NewWorld(43).Provinces;

            Assert.That(first.Select(p => p.Population), Is.Not.EqualTo(second.Select(p => p.Population)));
            Assert.That(first.Select(p => p.Governor.Honesty),
                Is.Not.EqualTo(second.Select(p => p.Governor.Honesty)));
            Assert.That(first.Select(p => p.Governor.Loyalty),
                Is.Not.EqualTo(second.Select(p => p.Governor.Loyalty)));
            Assert.That(first.Select(p => p.Governor.NameIndex),
                Is.Not.EqualTo(second.Select(p => p.Governor.NameIndex)));
        }

        [Test]
        public void CreateNew_EveryGovernorHasHisOwnName([Range(1, 20)] int seed)
        {
            var world = NewWorld(seed);

            Assert.That(world.Provinces.Select(p => p.Governor.NameIndex), Is.Unique);
            Assert.That(world.Provinces.Select(p => p.Governor.NameIndex),
                Is.All.InRange(0, world.Governors.Names.Count - 1));
        }

        [Test]
        public void CreateNew_TheCapitalAlwaysHasAnHonestGovernor([Range(1, 20)] int seed)
        {
            var world = NewWorld(seed);

            var governor = world.Provinces.Single(p => world.Map.GetById(p.ProvinceId).IsCapital).Governor;

            Assert.That(governor.Honesty, Is.EqualTo(100));
            Assert.That(governor.Loyalty, Is.EqualTo(80));
        }

        [Test]
        public void CreateNew_LoyaltyAndPopulationStayInTheirLimits([Range(1, 20)] int seed)
        {
            var world = NewWorld(seed);
            var rules = world.Governors;

            foreach (var province in world.Provinces)
            {
                var usual = world.Map.GetById(province.ProvinceId).StartPopulation;
                var spread = usual * rules.StartPopulationSpreadPerMille / 1000;
                Assert.That(province.Population, Is.InRange(usual - spread, usual + spread));
                Assert.That(province.Governor.Loyalty,
                    Is.InRange(rules.StartLoyaltyMin, rules.StartLoyaltyMax));
            }
        }

        [Test]
        public void CreateNew_GovernorsStartOnTheFirstDayAndHaveStolenNothing()
        {
            var governors = NewWorld(42).Provinces.Select(p => p.Governor).ToArray();

            Assert.That(governors.Select(g => g.AppointedOn), Is.All.EqualTo(new DateTime(1768, 1, 1)));
            Assert.That(governors.Select(g => g.StolenGold), Is.All.EqualTo(0));
        }

        [Test]
        public void CreateNew_GovernorsHideAsMuchAsTheirCharacterSays([Range(1, 20)] int seed)
        {
            var world = NewWorld(seed);

            foreach (var province in world.Provinces)
            {
                var governor = province.Governor;
                var people = governor.HiddenPopulationPerMille;
                var where = "province " + province.ProvinceId;
                Assert.That(people, Is.EqualTo(
                    LieFormula.HiddenPerMille(governor.Honesty, governor.Loyalty, world.Governors)), where);
                Assert.That(governor.HiddenOutputPerMille, Is.InRange(people * 80 / 100, people * 120 / 100), where);
            }
        }

        [Test]
        public void CreateNew_TheCapitalHidesNothing_ButOthersDo([Range(1, 20)] int seed)
        {
            var world = NewWorld(seed);

            var capital = world.Provinces.Single(p => world.Map.GetById(p.ProvinceId).IsCapital).Governor;

            Assert.That(capital.HiddenPopulationPerMille, Is.EqualTo(0));
            Assert.That(capital.HiddenOutputPerMille, Is.EqualTo(0));
            Assert.That(world.Provinces.Count(p => p.Governor.HiddenPopulationPerMille > 0), Is.GreaterThan(10));
        }

        /// <summary>
        /// If the traits followed each other, the loyalty that the player sees would give the lie away.
        /// </summary>
        [Test]
        public void CreateNew_LoyalGovernorsAreNotMoreHonest()
        {
            var governors = Enumerable.Range(1, 200).SelectMany(s => NewWorld(s).Provinces)
                .Where(p => p.ProvinceId != 1) // 1 is the capital
                .Select(p => p.Governor).ToArray();

            var loyal = governors.Where(g => g.Loyalty > 60).Average(g => g.Honesty);
            var disloyal = governors.Where(g => g.Loyalty <= 60).Average(g => g.Honesty);

            Assert.That(loyal, Is.EqualTo(50).Within(3));
            Assert.That(disloyal, Is.EqualTo(50).Within(3));
        }

        [Test]
        public void CreateNew_FewerNamesThanProvinces_Throws()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 })
            });
            var oneName = GovernorLoader.Load(TestGovernors.Json.Replace(
                @", ""Bekir"", ""Davud"", ""Emin"", ""Halil"", ""Osman""", ""), 1);

            var e = Assert.Throws<ArgumentException>(
                () => WorldFactory.CreateNew(map, TestEconomy.Create(), oneName, 42));

            Assert.That(e.Message, Does.Contain("not enough names"));
        }

        [TestCase(-1, 50, 50)]
        [TestCase(0, -1, 50)]
        [TestCase(0, 101, 50)]
        [TestCase(0, 50, -1)]
        [TestCase(0, 50, 101)]
        public void Constructor_NumberOutOfRange_Throws(int nameIndex, int honesty, int loyalty)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new Governor(nameIndex, honesty, loyalty, new DateTime(1768, 1, 1)));
        }
    }
}
