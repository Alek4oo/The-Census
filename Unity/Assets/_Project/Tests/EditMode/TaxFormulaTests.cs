using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>The tax of one province and what remains of it after the governor.</summary>
    public class TaxFormulaTests
    {
        /// <summary>One province with 10000 people that has just produced 174 units at the usual price.</summary>
        private static World OneProvince(ResourceType resource, int hiddenPeople = 0, int hiddenOutput = 0)
        {
            var map = new ProvinceRegistry(new[]
            {
                new Province(1, "a", "A", 0x000001, resource, true, new int[0], 10000, 2)
            });
            var world = WorldFactory.CreateNew(map, TestEconomy.Create(), TestGovernors.Create(), 42);
            world.Provinces[0].Station.LastOutput = 174000;
            world.Provinces[0].Governor.HiddenPopulationPerMille = hiddenPeople;
            world.Provinces[0].Governor.HiddenOutputPerMille = hiddenOutput;
            return world;
        }

        private static ProvinceTax TaxOfTheTruth(World world, ProvinceState province)
        {
            return TaxFormula.Calculate(world, province, province.Groups.Select(g => g.Size).ToArray(),
                province.Station.LastOutput);
        }

        private static ProvinceTax TaxOfTheDeclaration(World world, ProvinceState province)
        {
            var declaration = Declaration.Of(province);
            return TaxFormula.Calculate(world, province, declaration.GroupSizes, declaration.Output);
        }

        private static void PlayOneMonth(World world)
        {
            new DeclarationSystem().Tick(world);
            new BudgetSystem().Tick(world);
        }

        [Test]
        public void Calculate_Farm_Truth()
        {
            var world = OneProvince(ResourceType.Grain, 200, 200);

            var tax = TaxOfTheTruth(world, world.Provinces[0]);

            Assert.That(tax.Production, Is.EqualTo(17400));
            Assert.That(tax.Head, Is.EqualTo(11700));
            Assert.That(tax.MinedGold, Is.EqualTo(0));
            Assert.That(tax.Total, Is.EqualTo(29100));
        }

        [Test]
        public void Calculate_Farm_OneFifthHidden()
        {
            var world = OneProvince(ResourceType.Grain, 200, 200);

            var tax = TaxOfTheDeclaration(world, world.Provinces[0]);

            Assert.That(tax.Production, Is.EqualTo(13920));
            Assert.That(tax.Head, Is.EqualTo(9360));
            Assert.That(tax.Total, Is.EqualTo(23280));
        }

        [Test]
        public void Budget_TheGovernorKeepsTheDifference()
        {
            var world = OneProvince(ResourceType.Grain, 200, 200);

            PlayOneMonth(world);

            Assert.That(world.Provinces[0].Governor.StolenGold, Is.EqualTo(5820));
            Assert.That(world.Countries[0].LastBudget.ProductionTax, Is.EqualTo(13));
            Assert.That(world.Countries[0].LastBudget.HeadTax, Is.EqualTo(9));
        }

        [Test]
        public void Budget_GoldMine_AlsoGoesThroughTheGovernor()
        {
            var world = OneProvince(ResourceType.Gold, 0, 200);

            PlayOneMonth(world);

            Assert.That(world.Countries[0].LastBudget.GoldMines, Is.EqualTo(139)); // 139.2 of 174
            Assert.That(world.Provinces[0].Governor.StolenGold, Is.EqualTo(34800));
        }

        [Test]
        public void Budget_HonestGovernor_KeepsNothing()
        {
            var world = OneProvince(ResourceType.Grain);

            PlayOneMonth(world);

            Assert.That(world.Provinces[0].Governor.StolenGold, Is.EqualTo(0));
        }

        [Test]
        public void Budget_SmallThefts_AreNotLostInRounding()
        {
            // One per mille of the people pays about 0.01 gold a month.
            var world = OneProvince(ResourceType.Grain, 1);

            PlayOneMonth(world);
            var first = world.Provinces[0].Governor.StolenGold;
            for (var month = 2; month <= 100; month++)
                PlayOneMonth(world);

            Assert.That(first, Is.InRange(1, 999));
            Assert.That(world.Provinces[0].Governor.StolenGold, Is.EqualTo(100 * first));
        }

        [Test]
        public void RealGame_SentPlusStolenIsExactlyTheWholeTax([Values(1, 2, 3)] int seed)
        {
            var simulation = RealGame.Create((ulong)seed);
            var world = simulation.World;
            var stolenBefore = world.Provinces.Select(p => p.Governor.StolenGold).ToArray();

            while (world.Clock.Date.Year < 1778)
            {
                simulation.AdvanceDay();
                // On 1 January the people and the lies change after the budget.
                if (!world.Clock.IsMonthStart || world.Clock.IsYearStart)
                {
                    stolenBefore = world.Provinces.Select(p => p.Governor.StolenGold).ToArray();
                    continue;
                }

                for (var i = 0; i < world.Provinces.Count; i++)
                {
                    var province = world.Provinces[i];
                    var stolen = province.Governor.StolenGold - stolenBefore[i];
                    Assert.That(stolen, Is.GreaterThanOrEqualTo(0));
                    Assert.That(TaxOfTheDeclaration(world, province).Total + stolen,
                        Is.EqualTo(TaxOfTheTruth(world, province).Total));
                }

                var budget = world.Countries[0].LastBudget;
                var sent = world.Provinces.Sum(p => TaxOfTheDeclaration(world, p).Total);
                Assert.That(budget.Income, Is.InRange(sent / 1000 - 2, sent / 1000)); // three lines are rounded down
            }
        }
    }
}
