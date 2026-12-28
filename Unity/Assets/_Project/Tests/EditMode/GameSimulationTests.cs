using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class GameSimulationTests
    {
        /// <summary>Writes its name in a shared log every time it runs.</summary>
        private sealed class LoggingSystem : ISimulationSystem
        {
            private readonly string _name;
            private readonly List<string> _log;

            public TickRate Rate { get; }

            public LoggingSystem(string name, TickRate rate, List<string> log)
            {
                _name = name;
                Rate = rate;
                _log = log;
            }

            public void Tick(World world) => _log.Add(_name);
        }

        private sealed class LoggingEvent : IScheduledEvent
        {
            private readonly List<string> _log;

            public LoggingEvent(List<string> log)
            {
                _log = log;
            }

            public void Apply(World world) => _log.Add("event on day " + world.Clock.DayNumber);
        }

        private static ProvinceRegistry SmallMap()
        {
            return new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 })
            });
        }

        private static GameSimulation Create(params ISimulationSystem[] systems)
        {
            return new GameSimulation(
                WorldFactory.CreateNew(SmallMap(), TestEconomy.Create(), TestGovernors.Create(), 42), systems);
        }

        private static void Advance(GameSimulation simulation, int days)
        {
            for (var i = 0; i < days; i++)
                simulation.AdvanceDay();
        }

        [Test]
        public void AdvanceDay_WholeYear1768_RunsEachSystemAtItsRate()
        {
            var log = new List<string>();
            var simulation = Create(
                new LoggingSystem("day", TickRate.Daily, log),
                new LoggingSystem("month", TickRate.Monthly, log),
                new LoggingSystem("year", TickRate.Yearly, log));

            Advance(simulation, 366);

            Assert.That(log.Count(n => n == "day"), Is.EqualTo(366));
            Assert.That(log.Count(n => n == "month"), Is.EqualTo(12));
            Assert.That(log.Count(n => n == "year"), Is.EqualTo(1));
        }

        [Test]
        public void AdvanceDay_OnNewYear_KeepsTheOrderInsideTheDay()
        {
            var log = new List<string>();
            // Given in the "wrong" order on purpose: the rate decides, not the list.
            var simulation = Create(
                new LoggingSystem("year", TickRate.Yearly, log),
                new LoggingSystem("month", TickRate.Monthly, log),
                new LoggingSystem("day 1", TickRate.Daily, log),
                new LoggingSystem("day 2", TickRate.Daily, log));
            simulation.DayAdvanced += _ => log.Add("ui");
            simulation.World.Events.Schedule(366, new LoggingEvent(log));
            Advance(simulation, 365);
            log.Clear();

            simulation.AdvanceDay(); // 1 January 1769

            Assert.That(log, Is.EqualTo(new[] { "event on day 366", "day 1", "day 2", "month", "year", "ui" }));
        }

        [Test]
        public void AdvanceDay_ScheduledEvent_HappensOnItsDay()
        {
            var log = new List<string>();
            var simulation = Create();
            simulation.World.Events.Schedule(3, new LoggingEvent(log));

            Advance(simulation, 2);
            Assert.That(log, Is.Empty);

            Advance(simulation, 3);
            Assert.That(log, Is.EqualTo(new[] { "event on day 3" }));
        }

        [Test]
        public void DayAdvanced_GivesTheNewDate()
        {
            var simulation = Create();
            var date = default(DateTime);
            simulation.DayAdvanced += d => date = d;

            simulation.AdvanceDay();

            Assert.That(date, Is.EqualTo(new DateTime(1768, 1, 2)));
        }

        [Test]
        public void CreateNew_TooLittleFood_PopulationShrinksButOnlyAtNewYear()
        {
            // One small farm cannot feed the 20000 people of the two provinces.
            var simulation = GameSimulation.CreateNew(SmallMap(), TestEconomy.Create(), TestGovernors.Create(), 42);

            Advance(simulation, 365);
            Assert.That(simulation.World.Provinces.Select(p => p.Population), Is.All.EqualTo(10000));

            simulation.AdvanceDay(); // 1 January 1769
            Assert.That(simulation.World.Provinces.Select(p => p.Population), Is.All.InRange(8000, 9500));
        }
    }
}
