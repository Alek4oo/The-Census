using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>The reports of the governors and their way to the capital, in the real game.</summary>
    public class ProvinceReportTests
    {
        private static readonly DateTime FirstDay = new DateTime(1768, 1, 1);
        private static readonly DateTime FirstMonth = new DateTime(1768, 2, 1);

        private static ProvinceState Find(World world, string name)
        {
            return world.Provinces.Single(p => world.Map.GetById(p.ProvinceId).Name == name);
        }

        private static GameSimulation PlayUntil(DateTime date, ulong seed = 42)
        {
            var simulation = RealGame.Create(seed);
            while (simulation.World.Clock.Date < date)
                simulation.AdvanceDay();
            return simulation;
        }

        private static ProvinceReport Known(World world, string name)
        {
            return world.Knowledge.GetReport(Find(world, name).ProvinceId);
        }

        [TestCase("Constantinople", 0)]
        [TestCase("Edirne", 10)]
        [TestCase("Philippopolis", 20)]
        [TestCase("Sofia", 30)]
        [TestCase("Morea", 50)]
        [TestCase("Herzegovina", 50)]
        public void DaysFrom_TenForEveryBorder(string name, int days)
        {
            var world = RealGame.Create(42).World;

            Assert.That(world.CourierRoutes.DaysFrom(Find(world, name).ProvinceId), Is.EqualTo(days));
        }

        [Test]
        public void DaysFrom_NoWayByLand_IsLikeANeighbour()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new int[0]),
                new Province(2, "b", "B", 0x000002, ResourceType.Fish, false, new int[0])
            });

            Assert.That(new CourierRoutes(map, TestGovernors.Create()).DaysFrom(2), Is.EqualTo(10));
        }

        [Test]
        public void NewGame_ThereIsAlreadyAReportFromEveryProvince()
        {
            var world = RealGame.Create(42).World;

            foreach (var province in world.Provinces)
            {
                var report = world.Knowledge.GetReport(province.ProvinceId);
                Assert.That(report.WrittenOn, Is.EqualTo(FirstDay));
                Assert.That(report.ArrivesOn, Is.EqualTo(FirstDay));
                Assert.That(report.Declaration.Output, Is.GreaterThan(0));
                Assert.That(report.TaxSent, Is.GreaterThan(0));
            }
            Assert.That(world.Events.Count, Is.EqualTo(0));
        }

        [Test]
        public void NewGame_TheFirstReportSaysWhatTheFirstMonthWillBring()
        {
            var before = RealGame.Create(42).World;
            var after = PlayUntil(FirstMonth).World;

            for (var i = 0; i < before.Provinces.Count; i++)
            {
                var said = before.Knowledge.GetReport(before.Provinces[i].ProvinceId).Declaration;
                var later = after.Provinces[i].LastDeclaration;
                Assert.That(said.Output, Is.EqualTo(later.Output));
                Assert.That(said.GroupSizes, Is.EqualTo(later.GroupSizes));
            }
        }

        [Test]
        public void Sofia_ReportComesAfter30Days()
        {
            // Written on 1 February. 1768 is a leap year, so 30 days later is 2 March.
            var simulation = PlayUntil(new DateTime(1768, 3, 1));
            Assert.That(Known(simulation.World, "Sofia").WrittenOn, Is.EqualTo(FirstDay));

            simulation.AdvanceDay();

            var report = Known(simulation.World, "Sofia");
            Assert.That(report.WrittenOn, Is.EqualTo(FirstMonth));
            Assert.That(report.ArrivesOn, Is.EqualTo(new DateTime(1768, 3, 2)));
        }

        [Test]
        public void Constantinople_ReportComesOnTheSameDay()
        {
            var world = PlayUntil(FirstMonth).World;

            Assert.That(Known(world, "Constantinople").WrittenOn, Is.EqualTo(FirstMonth));
        }

        [Test]
        public void Report_HasTheDeclarationAndTheTaxOfItsMonth()
        {
            var world = PlayUntil(FirstMonth).World;
            var edirne = Find(world, "Edirne");
            var declaration = edirne.LastDeclaration;
            var tax = TaxFormula.Sent(world, edirne, declaration).Total;

            var later = PlayUntil(FirstMonth.AddDays(10)).World;

            var report = Known(later, "Edirne");
            Assert.That(report.ProvinceId, Is.EqualTo(edirne.ProvinceId));
            Assert.That(report.Source, Is.EqualTo(ReportSource.Governor));
            Assert.That(report.Declaration.GroupSizes, Is.EqualTo(declaration.GroupSizes));
            Assert.That(report.Declaration.Output, Is.EqualTo(declaration.Output));
            Assert.That(report.TaxSent, Is.EqualTo(tax));
        }

        [Test]
        public void ReportsOfOneMonth_TogetherHaveTheIncomeOfTheBudget()
        {
            var world = PlayUntil(FirstMonth).World;
            var onTheWay = world.Events.Waiting.Select(w => ((ReportArrived)w.Event).Report.TaxSent).Sum();

            var sent = onTheWay + Known(world, "Constantinople").TaxSent;

            Assert.That(world.Events.Count, Is.EqualTo(world.Provinces.Count - 1));
            // The three lines of the budget are rounded down.
            Assert.That(world.Countries[0].LastBudget.Income, Is.InRange(sent / 1000 - 2, sent / 1000));
        }

        [Test]
        public void Report_DoesNotChangeWithTheProvince()
        {
            var world = PlayUntil(FirstMonth).World;
            var report = Known(world, "Constantinople");
            var people = report.Declaration.Population;

            foreach (var group in Find(world, "Constantinople").Groups)
                group.Size = 0;

            Assert.That(Known(world, "Constantinople").Declaration.Population, Is.EqualTo(people));
        }

        [Test]
        public void Receive_AnOlderReport_ChangesNothing()
        {
            var world = PlayUntil(FirstMonth).World;
            var newest = Known(world, "Constantinople");

            world.Knowledge.Receive(new ProvinceReport(newest.ProvinceId, ReportSource.Governor, FirstDay,
                FirstMonth, newest.Declaration, 0));

            Assert.That(Known(world, "Constantinople"), Is.SameAs(newest));
        }

        [Test]
        public void SameSeed_GivesTheSameHash_WhileReportsAreOnTheWay()
        {
            var first = PlayUntil(new DateTime(1770, 2, 5)).World;
            var second = PlayUntil(new DateTime(1770, 2, 5)).World;

            Assert.That(first.Events.Count, Is.GreaterThan(0));
            Assert.That(StateHasher.Hash(first), Is.EqualTo(StateHasher.Hash(second)));
        }

        [Test]
        public void ForeignProvince_SendsNoReports()
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new[] { 2 }),
                new Province(2, "b", "B", 0x000002, ResourceType.Wood, false, new[] { 1 })
            });
            var world = new World(map, TestEconomy.Create(), TestGovernors.Create(), new SimClock(FirstDay),
                new DeterministicRandom(1),
                new[] { new Country(WorldFactory.OttomanEmpireId, "a", 0), new Country(2, "b", 0) },
                new[]
                {
                    TestEconomy.Province(1, WorldFactory.OttomanEmpireId, 10000),
                    TestEconomy.Province(2, 2, 10000)
                });

            new DeclarationSystem().Tick(world);
            new ReportSystem().Tick(world);

            Assert.That(world.Knowledge.GetReport(1), Is.Not.Null);
            Assert.That(world.Knowledge.GetReport(2), Is.Null);
            Assert.That(world.Events.Count, Is.EqualTo(0));
        }

        [Test]
        public void Constructor_ArrivesBeforeItIsWritten_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ProvinceReport(1, ReportSource.Governor, FirstMonth, FirstDay,
                new Declaration(new[] { 1, 1, 1, 1 }, 1), 0));
        }
    }
}
