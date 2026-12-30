using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class KnowledgeBaseTests
    {
        private const int Ottomans = WorldFactory.OttomanEmpireId;
        private const int Russia = 2;

        private World _world;
        private CommandProcessor _commands;

        /// <summary>Province 1 is Ottoman, 2 is Russian, 3 is Ottoman with a station of the highest level.</summary>
        [SetUp]
        public void SetUp()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1, 3 }),
                new Province(3, "c", "C", 0x000003, ResourceType.Wood, false, new[] { 2 })
            });
            _world = new World(map, TestEconomy.Create(), TestGovernors.Create(),
                new SimClock(new DateTime(1768, 1, 1)),
                new DeterministicRandom(1),
                new[] { new Country(Ottomans, "Ottoman Empire", 1000), new Country(Russia, "Russia", 1000) },
                new[]
                {
                    TestEconomy.Province(1, Ottomans, 10000, 2),
                    TestEconomy.Province(2, Russia, 10000),
                    TestEconomy.Province(3, Ottomans, 10000, 5)
                });
            _commands = new CommandProcessor(_world);
        }

        [Test]
        public void GetOrders_OwnProvince_ShowsTaxStationAndCost()
        {
            var orders = _world.Knowledge.GetOrders(1);

            Assert.That(orders.TaxLevel, Is.EqualTo(TaxLevel.Normal));
            Assert.That(orders.StationLevel, Is.EqualTo(2));
            Assert.That(orders.UpgradeDoneDate, Is.Null);
            Assert.That(orders.UpgradeCost, Is.EqualTo(440));
        }

        [Test]
        public void GetOrders_AfterACommand_ChangesAtOnce()
        {
            _commands.Submit(new SetTaxLevelCommand(Ottomans, 1, TaxLevel.High));
            _commands.Submit(new UpgradeStationCommand(Ottomans, 1));

            var orders = _world.Knowledge.GetOrders(1);
            Assert.That(orders.TaxLevel, Is.EqualTo(TaxLevel.High));
            Assert.That(orders.StationLevel, Is.EqualTo(2));
            Assert.That(orders.UpgradeDoneDate, Is.EqualTo(new DateTime(1768, 6, 29))); // 180 days later
            Assert.That(_world.Knowledge.Treasury, Is.EqualTo(560));
        }

        [Test]
        public void GetOrders_HighestLevel_HasNoCost()
        {
            Assert.That(_world.Knowledge.GetOrders(3).UpgradeCost, Is.Null);
        }

        [Test]
        public void GetGovernor_OwnProvince_ShowsWhatIsKnownAboutHim()
        {
            _world.Provinces[0].Governor = new Governor(5, 13, 62, new DateTime(1767, 4, 1));

            var governor = _world.Knowledge.GetGovernor(1);

            Assert.That(governor.Name, Is.EqualTo("Osman"));
            Assert.That(governor.Loyalty, Is.EqualTo(62));
            Assert.That(governor.AppointedOn, Is.EqualTo(new DateTime(1767, 4, 1)));
        }

        /// <summary>If you add something here, make sure that it does not show who lies.</summary>
        [Test]
        public void GovernorInfo_HasNothingAboutHisHonesty()
        {
            Assert.That(typeof(GovernorInfo).GetProperties().Select(p => p.Name),
                Is.EquivalentTo(new[] { "Name", "Loyalty", "AppointedOn" }));
        }

        [TestCase(2)] // belongs to Russia
        [TestCase(99)] // does not exist
        public void GetGovernor_NotOwnProvince_IsNull(int provinceId)
        {
            Assert.That(_world.Knowledge.GetGovernor(provinceId), Is.Null);
        }

        [TestCase(2)] // belongs to Russia
        [TestCase(99)] // does not exist
        public void GetOrders_NotOwnProvince_IsNull(int provinceId)
        {
            Assert.That(_world.Knowledge.GetOrders(provinceId), Is.Null);
        }
    }
}
