using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>
    /// The same seed and the same commands must always give the same game. Saves, bug reports and
    /// balance runs depend on it.
    /// </summary>
    public class DeterminismTests
    {
        private const int TenYears = 3653; // days from 1 January 1768 to 1 January 1778

        private static GameSimulation NewGame(ulong seed)
        {
            return GameSimulation.CreateNew(new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1, 3 }),
                new Province(3, "c", "C", 0x000003, ResourceType.Fish, false, new[] { 2 })
            }), TestEconomy.Create(), TestGovernors.Create(), seed);
        }

        /// <summary>Plays ten years and gives each command on its day.</summary>
        private static GameSimulation Play(ulong seed, params (int Day, ICommand Command)[] commands)
        {
            var simulation = NewGame(seed);
            while (simulation.World.Clock.DayNumber < TenYears)
            {
                foreach (var (_, command) in commands.Where(c => c.Day == simulation.World.Clock.DayNumber))
                    Assert.That(simulation.Commands.Submit(command).Success, Is.True);
                simulation.AdvanceDay();
            }
            return simulation;
        }

        private static ulong HashOf(GameSimulation simulation) => StateHasher.Hash(simulation.World);

        private static (int, ICommand) RaiseTaxOnDay100()
        {
            return (100, new SetTaxLevelCommand(WorldFactory.OttomanEmpireId, 2, TaxLevel.High));
        }

        [Test]
        public void SameSeedAndCommands_GiveTheSameWorld()
        {
            Assert.That(HashOf(Play(42, RaiseTaxOnDay100())), Is.EqualTo(HashOf(Play(42, RaiseTaxOnDay100()))));
        }

        [Test]
        public void DifferentSeed_GivesDifferentWorld()
        {
            // Compare the provinces too: the hash alone would differ just because of Random.State.
            var first = Play(42);
            var second = Play(43);

            Assert.That(HashOf(first), Is.Not.EqualTo(HashOf(second)));
            Assert.That(first.World.Provinces.Select(p => p.Population),
                Is.Not.EqualTo(second.World.Provinces.Select(p => p.Population)));
        }

        [Test]
        public void ExtraCommand_GivesDifferentWorld()
        {
            Assert.That(HashOf(Play(42, RaiseTaxOnDay100())), Is.Not.EqualTo(HashOf(Play(42))));
        }

        [Test]
        public void ReplayingTheHistory_GivesTheSameWorld()
        {
            var original = Play(42, RaiseTaxOnDay100());

            var replay = Play(42, original.Commands.History.Select(r => (r.Day, r.Command)).ToArray());

            Assert.That(HashOf(replay), Is.EqualTo(HashOf(original)));
        }

        private sealed class EmptyEvent : IScheduledEvent
        {
            public void Apply(World world)
            {
            }
        }

        private static IEnumerable<TestCaseData> Changes()
        {
            yield return Change("Date", w => w.Clock.AdvanceDay());
            yield return Change("Random", w => w.Random.NextInt(0, 10));
            yield return Change("Events", w => w.Events.Schedule(5, new EmptyEvent()));
            yield return Change("Price", w => w.Market[Good.Food].Price++);
            yield return Change("Supply", w => w.Market[Good.Wood].Supply++);
            yield return Change("Need", w => w.Market[Good.Stone].Need++);
            yield return Change("Demand", w => w.Market[Good.Food].Demand++);
            yield return Change("ConstructionDemand", w => w.Market[Good.Wood].ConstructionDemand++);
            yield return Change("Treasury", w => w.Countries[0].Treasury++);
            yield return ChangeBudget("ProductionTax", new MonthlyBudget(1, 0, 0, 0, 0, 0));
            yield return ChangeBudget("HeadTax", new MonthlyBudget(0, 1, 0, 0, 0, 0));
            yield return ChangeBudget("GoldMines", new MonthlyBudget(0, 0, 1, 0, 0, 0));
            yield return ChangeBudget("Salaries", new MonthlyBudget(0, 0, 0, 1, 0, 0));
            yield return ChangeBudget("StationUpkeep", new MonthlyBudget(0, 0, 0, 0, 1, 0));
            yield return ChangeBudget("CourtAndArmy", new MonthlyBudget(0, 0, 0, 0, 0, 1));
            yield return Change("Report", w => w.Knowledge.LatestEconomy =
                new EconomyReport(w.Clock.Date, new GoodReport[0], MonthlyBudget.Empty));
            yield return Change("Owner", w => w.Provinces[1].OwnerId = 2);
            yield return Change("GroupSize", w => w.Provinces[1].Groups[0].Size++);
            yield return Change("FoodSum", w => w.Provinces[1].Groups[0].FoodSum++);
            yield return Change("ComfortSum", w => w.Provinces[1].Groups[3].ComfortSum++);
            yield return Change("StationLevel", w => w.Provinces[1].Station.Level++);
            yield return Change("StationUpgrade", w => w.Provinces[1].Station.UpgradeDoneDay = 0);
            yield return Change("StationOutput", w => w.Provinces[1].Station.LastOutput++);
            yield return Change("Yield", w => w.Provinces[1].YieldPerMille++);
            yield return Change("TaxLevel", w => w.Provinces[1].TaxLevel = TaxLevel.Low);
            yield return ChangeGovernor("Name",
                g => new Governor(5 - g.NameIndex, g.Honesty, g.Loyalty, g.AppointedOn));
            yield return ChangeGovernor("Honesty",
                g => new Governor(g.NameIndex, 100 - g.Honesty, g.Loyalty, g.AppointedOn));
            yield return ChangeGovernor("Date",
                g => new Governor(g.NameIndex, g.Honesty, g.Loyalty, g.AppointedOn.AddDays(1)));
            yield return Change("Loyalty", w => w.Provinces[1].Governor.Loyalty--);
            yield return Change("HiddenPopulation", w => w.Provinces[1].Governor.HiddenPopulationPerMille++);
            yield return Change("HiddenOutput", w => w.Provinces[1].Governor.HiddenOutputPerMille++);
            yield return Change("StolenGold", w => w.Provinces[1].Governor.StolenGold++);
            yield return ChangeDeclaration("Peasants", new Declaration(new[] { 2, 1, 1, 1 }, 1));
            yield return ChangeDeclaration("Elite", new Declaration(new[] { 1, 1, 1, 2 }, 1));
            yield return ChangeDeclaration("Output", new Declaration(new[] { 1, 1, 1, 1 }, 2));
            yield return ChangeDeclaration("Missing", null);
        }

        /// <summary>The first report, and the same with one difference each.</summary>
        private static IEnumerable<TestCaseData> OtherReports()
        {
            var day = new DateTime(1768, 2, 1);
            var truth = new Declaration(new[] { 1, 1, 1, 1 }, 1);
            yield return OtherReport("Province", new ProvinceReport(3, 0, day, day.AddDays(9), truth, 1));
            yield return OtherReport("Source", new ProvinceReport(2, (ReportSource)1, day, day.AddDays(9), truth, 1));
            yield return OtherReport("WrittenOn", new ProvinceReport(2, 0, day.AddDays(1), day.AddDays(9), truth, 1));
            yield return OtherReport("ArrivesOn", new ProvinceReport(2, 0, day, day.AddDays(8), truth, 1));
            yield return OtherReport("People",
                new ProvinceReport(2, 0, day, day.AddDays(9), new Declaration(new[] { 1, 2, 1, 1 }, 1), 1));
            yield return OtherReport("Output",
                new ProvinceReport(2, 0, day, day.AddDays(9), new Declaration(new[] { 1, 1, 1, 1 }, 2), 1));
            yield return OtherReport("TaxSent", new ProvinceReport(2, 0, day, day.AddDays(9), truth, 2));
        }

        private static TestCaseData OtherReport(string name, ProvinceReport report)
        {
            return new TestCaseData(report).SetName("Hash_NoticesInAReport_" + name);
        }

        /// <summary>Both while the courier is on the way and after he has come.</summary>
        [TestCaseSource(nameof(OtherReports))]
        public void Hash_ChangesWhenAReportIsDifferent(ProvinceReport other)
        {
            var day = new DateTime(1768, 2, 1);
            var usual = new ProvinceReport(2, ReportSource.Governor, day, day.AddDays(9),
                new Declaration(new[] { 1, 1, 1, 1 }, 1), 1);

            Assert.That(HashWith(w => w.Events.Schedule(40, new ReportArrived(other))),
                Is.Not.EqualTo(HashWith(w => w.Events.Schedule(40, new ReportArrived(usual)))));
            Assert.That(HashWith(w => w.Knowledge.Receive(other)),
                Is.Not.EqualTo(HashWith(w => w.Knowledge.Receive(usual))));
        }

        [Test]
        public void Hash_NoticesTheDayOfAnEvent()
        {
            Assert.That(HashWith(w => w.Events.Schedule(5, new EmptyEvent())),
                Is.Not.EqualTo(HashWith(w => w.Events.Schedule(6, new EmptyEvent()))));
        }

        private static ulong HashWith(Action<World> change)
        {
            var world = NewGame(42).World;
            change(world);
            return StateHasher.Hash(world);
        }

        private static TestCaseData ChangeBudget(string line, MonthlyBudget budget)
        {
            return Change("Budget" + line, w => w.Countries[0].LastBudget = budget);
        }

        private static TestCaseData ChangeDeclaration(string part, Declaration declaration)
        {
            return Change("Declaration" + part, w => w.Provinces[1].LastDeclaration = declaration);
        }

        private static TestCaseData ChangeGovernor(string name, Func<Governor, Governor> change)
        {
            return Change("Governor" + name, w => w.Provinces[1].Governor = change(w.Provinces[1].Governor));
        }

        private static TestCaseData Change(string name, Action<World> change)
        {
            return new TestCaseData(change).SetName("Hash_Notices_" + name);
        }

        /// <summary>When a new value is added to the world, add it to StateHasher and here.</summary>
        [TestCaseSource(nameof(Changes))]
        public void Hash_ChangesWhenOneValueChanges(Action<World> change)
        {
            var world = NewGame(42).World;
            world.Provinces[1].LastDeclaration = new Declaration(new[] { 1, 1, 1, 1 }, 1);
            var before = StateHasher.Hash(world);

            change(world);

            Assert.That(StateHasher.Hash(world), Is.Not.EqualTo(before));
        }
    }
}
