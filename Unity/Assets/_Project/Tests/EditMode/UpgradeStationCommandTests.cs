using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class UpgradeStationCommandTests
    {
        private const int Ottomans = WorldFactory.OttomanEmpireId;

        /// <summary>A small map. The farm in province 1 has level 2 and enough people for level 3.</summary>
        private static GameSimulation NewGame(long treasury = 1000)
        {
            var simulation = GameSimulation.CreateNew(new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }, 20000, 2),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 }, 10000, 5)
            }), TestEconomy.Create(), TestGovernors.Create(), 42);
            simulation.World.Countries[0].Treasury = treasury;
            return simulation;
        }

        private static void Advance(GameSimulation simulation, int days)
        {
            for (var i = 0; i < days; i++)
                simulation.AdvanceDay();
        }

        private static CommandResult Upgrade(GameSimulation simulation, int provinceId = 1, int countryId = Ottomans)
        {
            return simulation.Commands.Submit(new UpgradeStationCommand(countryId, provinceId));
        }

        [TestCase(1, 220)]
        [TestCase(2, 440)] // 200 gold + 80 wood * 1.50 + 40 stone * 3.00
        [TestCase(4, 880)]
        public void Cost_AtTheBasePrices(int level, long expected)
        {
            var world = NewGame().World;
            world.Provinces[0].Station.Level = level;

            Assert.That(UpgradeStationCommand.Cost(world, world.Provinces[0]), Is.EqualTo(expected));
        }

        [Test]
        public void Cost_ExpensiveWood_CostsMore()
        {
            var world = NewGame().World;
            world.Market[Good.Wood].Price = 300;

            Assert.That(UpgradeStationCommand.Cost(world, world.Provinces[0]), Is.EqualTo(560));
        }

        [Test]
        public void Submit_TakesTheGoldAtOnce()
        {
            var simulation = NewGame(440);

            Assert.That(Upgrade(simulation).Success, Is.True);
            Assert.That(simulation.World.Countries[0].Treasury, Is.EqualTo(0));
        }

        [Test]
        public void Submit_NewLevelComesAfter180Days()
        {
            var simulation = NewGame();
            var station = simulation.World.Provinces[0].Station;
            Upgrade(simulation);

            Advance(simulation, 179);
            Assert.That(station.Level, Is.EqualTo(2));
            Assert.That(station.UpgradeDoneDay, Is.EqualTo(180));

            Advance(simulation, 1);
            Assert.That(station.Level, Is.EqualTo(3));
            Assert.That(station.UpgradeDoneDay, Is.Null);
        }

        [Test]
        public void Submit_FinishedUpgrade_ProducesMore()
        {
            var simulation = NewGame();
            var station = simulation.World.Provinces[0].Station;
            Advance(simulation, 31);
            var before = station.LastOutput;

            Upgrade(simulation);
            Advance(simulation, 220);

            Assert.That(before, Is.EqualTo(3000 * 58));
            Assert.That(station.LastOutput, Is.EqualTo(4500 * 58));
        }

        [Test]
        public void Submit_MaterialsAreBoughtOnlyOnTheNextMarketDay()
        {
            var simulation = NewGame();
            var stone = simulation.World.Market[Good.Stone];
            Upgrade(simulation);
            Assert.That(stone.ConstructionDemand, Is.EqualTo(40000));

            Advance(simulation, 31); // 1 February
            Assert.That(stone.Demand, Is.EqualTo(stone.Need + 40000));
            Assert.That(stone.ConstructionDemand, Is.EqualTo(0));

            Advance(simulation, 29); // 1 March
            Assert.That(stone.Demand, Is.LessThanOrEqualTo(stone.Need));
        }

        [Test]
        public void Submit_SecondOrderDuringTheWork_IsRefused()
        {
            var simulation = NewGame(5000);
            Upgrade(simulation);

            Assert.That(Upgrade(simulation).Error, Does.Contain("already being upgraded"));

            Advance(simulation, 180);
            Assert.That(Upgrade(simulation).Success, Is.True);
        }

        [TestCase(99, Ottomans, 5000, "no province with id 99")]
        [TestCase(1, 2, 5000, "belongs to another country")]
        [TestCase(2, Ottomans, 5000, "already at the highest level")]
        [TestCase(1, Ottomans, 439, "costs 440, but the treasury has 439")]
        [TestCase(1, Ottomans, -50, "Not enough gold")]
        public void Submit_NotAllowed_ExplainsWhyAndChangesNothing(int provinceId, int countryId, long treasury,
            string expectedError)
        {
            var simulation = NewGame(treasury);
            var before = StateHasher.Hash(simulation.World);

            var result = Upgrade(simulation, provinceId, countryId);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Error, Does.Contain(expectedError));
            Assert.That(StateHasher.Hash(simulation.World), Is.EqualTo(before));
        }

        [Test]
        public void ReplayingTheHistory_GivesTheSameWorld()
        {
            var original = NewGame();
            Advance(original, 50);
            Upgrade(original);
            Advance(original, 350);

            var replay = NewGame();
            var record = original.Commands.History.Single();
            Advance(replay, record.Day);
            replay.Commands.Submit(record.Command);
            Advance(replay, 350);

            Assert.That(StateHasher.Hash(replay.World), Is.EqualTo(StateHasher.Hash(original.World)));
        }
    }
}
