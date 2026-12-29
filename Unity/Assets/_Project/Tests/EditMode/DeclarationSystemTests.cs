using System;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class DeclarationSystemTests
    {
        /// <summary>
        /// One province with 10000 people (8000, 1400, 400 and 200) that has just produced 174 grain, and a
        /// governor who hides this part of both.
        /// </summary>
        private static ProvinceState Declared(int hiddenPeople, int hiddenOutput)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, ResourceType.Grain, true, new int[0], 10000, 2)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), 42);
            var province = world.Provinces[0];
            province.Station.LastOutput = 174000;
            province.Governor.HiddenPopulationPerMille = hiddenPeople;
            province.Governor.HiddenOutputPerMille = hiddenOutput;

            new DeclarationSystem().Tick(world);
            return province;
        }

        [Test]
        public void Tick_HonestGovernor_TellsTheTruth()
        {
            var declaration = Declared(0, 0).LastDeclaration;

            Assert.That(declaration.GroupSizes, Is.EqualTo(new[] { 8000, 1400, 400, 200 }));
            Assert.That(declaration.Output, Is.EqualTo(174000));
        }

        [Test]
        public void Tick_Hides200PerMille_DeclaresTheRest()
        {
            var province = Declared(200, 200);

            Assert.That(province.LastDeclaration.GroupSizes, Is.EqualTo(new[] { 6400, 1120, 320, 160 }));
            Assert.That(province.LastDeclaration.Population, Is.EqualTo(8000));
            Assert.That(province.LastDeclaration.Output, Is.EqualTo(139200));
            Assert.That(province.Population, Is.EqualTo(10000), "the truth stays the same");
        }

        [Test]
        public void Tick_PeopleAndOutputAreHiddenSeparately()
        {
            Assert.That(Declared(200, 0).LastDeclaration.Output, Is.EqualTo(174000));
            Assert.That(Declared(0, 200).LastDeclaration.Population, Is.EqualTo(10000));
        }

        [Test]
        public void Tick_PopulationIsTheSumOfTheRoundedGroups()
        {
            // 333 per mille less: 5336, 933.8, 266.8 and 133.4. The whole population would give 6670.
            var declaration = Declared(333, 0).LastDeclaration;

            Assert.That(declaration.GroupSizes, Is.EqualTo(new[] { 5336, 933, 266, 133 }));
            Assert.That(declaration.Population, Is.EqualTo(6668));
        }

        [Test]
        public void Of_VeryBigNumbers_DoNotOverflow()
        {
            var province = Declared(200, 200);
            province.Groups[0].Size = 2000000000;

            Assert.That(Declaration.Of(province, 0).GroupSizes[0], Is.EqualTo(1600000000));
        }

        [Test]
        public void LastDeclaration_DoesNotChangeWithTheProvince()
        {
            var province = Declared(0, 0);

            province.Groups[0].Size = 1;
            province.Station.LastOutput = 1;

            Assert.That(province.LastDeclaration.Population, Is.EqualTo(10000));
            Assert.That(province.LastDeclaration.Output, Is.EqualTo(174000));
        }

        [Test]
        public void Constructor_NotOneSizeForEachClass_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Declaration(new[] { 1, 2, 3 }, 0));
        }

        [Test]
        public void RealGame_EveryMonthTheDeclarationFollowsTheRules_For20Years()
        {
            var simulation = RealGame.Create(42);
            var world = simulation.World;
            var capital = world.Provinces.Single(p => world.Map.GetById(p.ProvinceId).IsCapital);

            while (world.Clock.Date.Year < 1788)
            {
                simulation.AdvanceDay();
                // On 1 January the people and the lies change after the declaration.
                if (!world.Clock.IsMonthStart || world.Clock.IsYearStart)
                    continue;

                Assert.That(capital.LastDeclaration.Population, Is.EqualTo(capital.Population));
                Assert.That(capital.LastDeclaration.Output, Is.EqualTo(capital.Station.LastOutput));
                foreach (var province in world.Provinces)
                {
                    Assert.That(province.LastDeclaration.Population, Is.InRange(1, province.Population));
                    Assert.That(province.LastDeclaration.Output, Is.InRange(1, province.Station.LastOutput));
                }
            }
        }
    }
}
