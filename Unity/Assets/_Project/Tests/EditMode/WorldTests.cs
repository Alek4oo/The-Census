using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class WorldTests
    {
        /// <summary>A small map with provinces 1, 2 and 3, so the tests do not depend on provinces.json.</summary>
        private static ProvinceRegistry SmallMap()
        {
            return new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1, 3 }, 20000, 4),
                new Province(3, "c", "C", 0x000003, ResourceType.Fish, false, new[] { 2 })
            });
        }

        private static World Create(IEnumerable<Country> countries, params ProvinceState[] provinces)
        {
            return new World(SmallMap(), TestEconomy.Create(), TestGovernors.Create(),
                new SimClock(new DateTime(1768, 1, 1)),
                new DeterministicRandom(1), countries, provinces);
        }

        private static Country[] OneCountry() => new[] { new Country(1, "Ottoman Empire", 1000) };

        [Test]
        public void CreateNew_HasOneOttomanStatePerProvince()
        {
            var world = WorldFactory.CreateNew(SmallMap(), TestEconomy.Create(), TestGovernors.Create(), 42);

            Assert.That(world.Clock.Date, Is.EqualTo(new DateTime(1768, 1, 1)));
            Assert.That(world.Countries.Single().Name, Is.EqualTo("Ottoman Empire"));
            Assert.That(world.Provinces.Select(p => p.ProvinceId), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(world.Provinces.All(p => p.OwnerId == WorldFactory.OttomanEmpireId), Is.True);
            Assert.That(world.Provinces.All(p => p.TaxLevel == TaxLevel.Normal), Is.True);
            Assert.That(world.Provinces.Select(p => p.Population), Is.EqualTo(new[] { 10000, 20000, 10000 }));
            Assert.That(world.Provinces.Select(p => p.Station.Level), Is.EqualTo(new[] { 1, 4, 1 }));
        }

        [Test]
        public void Constructor_UnorderedProvinces_AreSortedById()
        {
            var world = Create(OneCountry(),
                TestEconomy.Province(3, 1, 30), TestEconomy.Province(1, 1, 10), TestEconomy.Province(2, 1, 20));

            Assert.That(world.Provinces.Select(p => p.ProvinceId), Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void TryGet_FindsByIdAndReturnsFalseForUnknownId()
        {
            var world = Create(OneCountry(),
                TestEconomy.Province(1, 1, 10), TestEconomy.Province(2, 1, 20), TestEconomy.Province(3, 1, 30));

            Assert.That(world.TryGetProvince(2, out var province), Is.True);
            Assert.That(province.Population, Is.EqualTo(20));
            Assert.That(world.TryGetProvince(99, out _), Is.False);
            Assert.That(world.TryGetCountry(1, out var country), Is.True);
            Assert.That(country.Treasury, Is.EqualTo(1000));
            Assert.That(world.TryGetCountry(99, out _), Is.False);
        }

        [Test]
        public void Constructor_UnknownOwner_Throws()
        {
            var e = Assert.Throws<ArgumentException>(() => Create(OneCountry(),
                TestEconomy.Province(1, 1, 10), TestEconomy.Province(2, 7, 20), TestEconomy.Province(3, 1, 30)));

            Assert.That(e.Message, Does.Contain("unknown country 7"));
        }

        [Test]
        public void Constructor_ProvinceWithoutState_Throws()
        {
            var e = Assert.Throws<ArgumentException>(() => Create(OneCountry(),
                TestEconomy.Province(1, 1, 10), TestEconomy.Province(2, 1, 20)));

            Assert.That(e.Message, Does.Contain("has no state"));
        }

        [Test]
        public void Constructor_StateForProvinceNotOnMap_Throws()
        {
            var e = Assert.Throws<ArgumentException>(() => Create(OneCountry(),
                TestEconomy.Province(1, 1, 10), TestEconomy.Province(2, 1, 20), TestEconomy.Province(3, 1, 30),
                TestEconomy.Province(4, 1, 40)));

            Assert.That(e.Message, Does.Contain("not on the map"));
        }

        [Test]
        public void Constructor_TwoStatesForOneProvince_Throws()
        {
            var e = Assert.Throws<ArgumentException>(() => Create(OneCountry(),
                TestEconomy.Province(1, 1, 10), TestEconomy.Province(1, 1, 10)));

            Assert.That(e.Message, Does.Contain("two states"));
        }

        [Test]
        public void Constructor_GovernorWithUnknownName_Throws()
        {
            var province = TestEconomy.Province(1, 1, 10);
            province.Governor = new Governor(TestGovernors.MaxProvinces, 100, 80, new DateTime(1768, 1, 1));

            var e = Assert.Throws<ArgumentException>(() => Create(OneCountry(), province));

            Assert.That(e.Message, Does.Contain("unknown name"));
        }

        [Test]
        public void Constructor_DuplicateCountry_Throws()
        {
            var countries = new[] { new Country(1, "A", 0), new Country(1, "B", 0) };

            var e = Assert.Throws<ArgumentException>(() => Create(countries));

            Assert.That(e.Message, Does.Contain("Duplicate country id 1"));
        }

        [TestCase(0, "Ottoman Empire")]
        [TestCase(1, " ")]
        public void Country_InvalidData_Throws(int id, string name)
        {
            Assert.Throws<ArgumentException>(() => new Country(id, name, 0));
        }
    }
}
