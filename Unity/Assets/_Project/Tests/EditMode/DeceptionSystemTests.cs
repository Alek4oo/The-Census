using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class DeceptionSystemTests
    {
        /// <summary>A world with one province. Its governor hides nothing yet, whatever his character is.</summary>
        private static World WithGovernor(int honesty, int loyalty)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new int[0], 10000, 2)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.CreateWithLies(), 42);
            world.Provinces[0].Governor = new Governor(0, honesty, loyalty, new DateTime(1768, 1, 1));
            return world;
        }

        private static void Tick(World world, int years = 1)
        {
            for (var i = 0; i < years; i++)
                new DeceptionSystem().Tick(world);
        }

        [Test]
        public void Tick_HonestGovernor_NeverStartsToLie()
        {
            var world = WithGovernor(80, 0);

            Tick(world, 20);

            Assert.That(world.Provinces[0].Governor.HiddenPopulationPerMille, Is.EqualTo(0));
            Assert.That(world.Provinces[0].Governor.HiddenOutputPerMille, Is.EqualTo(0));
        }

        [Test]
        public void Tick_LoyaltyFalls_TheLieGrowsSlowly()
        {
            var world = WithGovernor(50, 70); // wants 90
            var governor = world.Provinces[0].Governor;
            governor.HiddenPopulationPerMille = 90;

            governor.Loyalty = 25; // now wants 135

            Tick(world);
            Assert.That(governor.HiddenPopulationPerMille, Is.EqualTo(100));
            Tick(world);
            Assert.That(governor.HiddenPopulationPerMille, Is.EqualTo(110));
            Tick(world, 10);
            Assert.That(governor.HiddenPopulationPerMille, Is.EqualTo(135), "it must stop there");
        }

        [Test]
        public void Tick_LoyaltyRises_TheLieShrinksSlowly()
        {
            var world = WithGovernor(50, 70); // wants 90
            var governor = world.Provinces[0].Governor;
            governor.HiddenPopulationPerMille = 135;

            Tick(world);
            Assert.That(governor.HiddenPopulationPerMille, Is.EqualTo(125));
            Tick(world, 10);
            Assert.That(governor.HiddenPopulationPerMille, Is.EqualTo(90));
        }

        [Test]
        public void Tick_HiddenOutput_MovesByAtMost50_AndStaysCloseToTheHiddenPeople()
        {
            var world = WithGovernor(0, 60); // wants 240, so 192 to 288 of the output
            var governor = world.Provinces[0].Governor;

            Tick(world);
            Assert.That(governor.HiddenOutputPerMille, Is.EqualTo(50));

            Tick(world, 10);
            for (var year = 0; year < 100; year++)
            {
                var before = governor.HiddenOutputPerMille;
                Tick(world);
                Assert.That(governor.HiddenOutputPerMille, Is.InRange(192, 288));
                Assert.That(governor.HiddenOutputPerMille, Is.InRange(before - 50, before + 50));
            }
        }

        [Test]
        public void RealGame_TheLiesChangeOnlyOnNewYear()
        {
            var simulation = RealGame.Create(42);
            var world = simulation.World;
            var changes = 0;

            while (world.Clock.Date.Year < 1773)
            {
                var before = Lies(world);
                simulation.AdvanceDay();
                if (Lies(world).SequenceEqual(before))
                    continue;

                changes++;
                Assert.That(world.Clock.IsYearStart, Is.True, world.Clock.Date.ToString("yyyy-MM-dd"));
            }

            Assert.That(changes, Is.EqualTo(5));
        }

        private static (int, int)[] Lies(World world)
        {
            return world.Provinces
                .Select(p => (p.Governor.HiddenPopulationPerMille, p.Governor.HiddenOutputPerMille)).ToArray();
        }
    }
}
