using System;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class CommandTests
    {
        private const int Ottomans = 1;
        private const int Russia = 2;

        private World _world;
        private CommandProcessor _commands;

        /// <summary>Province 1 is Ottoman and province 2 is Russian.</summary>
        [SetUp]
        public void SetUp()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "Edirne", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "Kiev", 0x000002, ResourceType.Wood, false, new[] { 1 })
            });
            _world = new World(map, TestEconomy.Create(), TestGovernors.Create(),
                new SimClock(new DateTime(1768, 1, 1)),
                new DeterministicRandom(1),
                new[] { new Country(Ottomans, "Ottoman Empire", 0), new Country(Russia, "Russia", 0) },
                new[] { TestEconomy.Province(1, Ottomans, 100), TestEconomy.Province(2, Russia, 100) });
            _commands = new CommandProcessor(_world);
        }

        private TaxLevel TaxOf(int provinceId)
        {
            _world.TryGetProvince(provinceId, out var province);
            return province.TaxLevel;
        }

        [Test]
        public void Submit_ValidCommand_ChangesTheTax()
        {
            var result = _commands.Submit(new SetTaxLevelCommand(Ottomans, 1, TaxLevel.High));

            Assert.That(result.Success, Is.True);
            Assert.That(result.Error, Is.Null);
            Assert.That(TaxOf(1), Is.EqualTo(TaxLevel.High));
            Assert.That(TaxOf(2), Is.EqualTo(TaxLevel.Normal));
        }

        [Test]
        public void Submit_ValidCommand_IsRememberedWithItsDay()
        {
            var command = new SetTaxLevelCommand(Ottomans, 1, TaxLevel.High);
            _world.Clock.AdvanceDay();
            _world.Clock.AdvanceDay();

            _commands.Submit(command);

            Assert.That(_commands.History.Count, Is.EqualTo(1));
            Assert.That(_commands.History[0].Day, Is.EqualTo(2));
            Assert.That(_commands.History[0].Command, Is.SameAs(command));
        }

        [Test]
        public void CommandExecuted_IsRaisedOnlyForAcceptedCommands()
        {
            var raised = 0;
            _commands.CommandExecuted += () => raised++;

            _commands.Submit(new SetTaxLevelCommand(Ottomans, 2, TaxLevel.High)); // refused
            Assert.That(raised, Is.EqualTo(0));

            _commands.Submit(new SetTaxLevelCommand(Ottomans, 1, TaxLevel.High));
            Assert.That(raised, Is.EqualTo(1));
        }

        [TestCase(Ottomans, 2, TaxLevel.High, "Kiev belongs to another country")]
        [TestCase(Ottomans, 99, TaxLevel.High, "no province with id 99")]
        [TestCase(Ottomans, 1, (TaxLevel)99, "Unknown tax level")]
        public void Submit_InvalidCommand_IsRefusedAndChangesNothing(int countryId, int provinceId,
            TaxLevel level, string expectedError)
        {
            var result = _commands.Submit(new SetTaxLevelCommand(countryId, provinceId, level));

            Assert.That(result.Success, Is.False);
            Assert.That(result.Error, Does.Contain(expectedError));
            Assert.That(TaxOf(1), Is.EqualTo(TaxLevel.Normal));
            Assert.That(TaxOf(2), Is.EqualTo(TaxLevel.Normal));
            Assert.That(_commands.History, Is.Empty);
        }

        [Test]
        public void Submit_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _commands.Submit(null));
        }
    }
}
