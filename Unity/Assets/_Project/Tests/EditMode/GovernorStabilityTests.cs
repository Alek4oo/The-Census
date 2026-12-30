using System.Linq;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>
    /// Plays the real game for 20 years without a player, with 20 different seeds, so with 20 different sets of
    /// liars. The state must survive them, and the lies must follow their rules every month.
    /// </summary>
    public class GovernorStabilityTests
    {
        private const int EndYear = 1788;

        [Test]
        public void TwentyYears_TheStateSurvivesItsGovernors([Range(1, 20)] int seed)
        {
            var simulation = RealGame.Create((ulong)seed);
            var world = simulation.World;
            long collected = 0; // whole gold

            while (world.Clock.Date.Year < EndYear)
            {
                var stolenBefore = Stolen(world);
                simulation.AdvanceDay();
                if (!world.Clock.IsMonthStart)
                    continue;

                collected += world.Countries[0].LastBudget.Income;
                CheckMonth(world, Stolen(world) - stolenBefore);
            }

            var stolen = Stolen(world) / 1000;
            Assert.That(100.0 * stolen / (collected + stolen), Is.InRange(4, 16), "stolen part of the taxes in %");

            var honest = world.Provinces.Select(p => p.Governor)
                .Where(g => g.Honesty >= world.Governors.HonestFrom).ToArray();
            Assert.That(honest, Is.Not.Empty); // at least the one in the capital
            Assert.That(honest.Select(g => g.StolenGold), Is.All.EqualTo(0));
            Assert.That(honest.Select(g => g.HiddenPopulationPerMille), Is.All.EqualTo(0));
        }

        private static void CheckMonth(World world, long stolenThisMonth)
        {
            var date = world.Clock.Date.ToString("yyyy-MM");
            Assert.That(world.Countries[0].Treasury, Is.GreaterThan(0), $"{date}: treasury");
            Assert.That(stolenThisMonth, Is.GreaterThan(0), $"{date}: stolen gold");

            // On 1 January the people and the lies change after the declaration and the budget.
            if (world.Clock.IsYearStart)
                return;

            foreach (var province in world.Provinces)
            {
                Assert.That(province.LastDeclaration.Population, Is.LessThanOrEqualTo(province.Population), date);
                Assert.That(province.LastDeclaration.Output, Is.LessThanOrEqualTo(province.Station.LastOutput), date);
            }

            var sent = world.Provinces.Sum(p => TaxFormula.Sent(world, p, p.LastDeclaration).Total);
            var due = world.Provinces.Sum(p => TaxFormula.Calculate(world, p,
                p.Groups.Select(g => g.Size).ToArray(), p.Station.LastOutput).Total);
            Assert.That(sent + stolenThisMonth, Is.EqualTo(due), $"{date}: sent and stolen are the whole tax");
        }

        private static long Stolen(World world) => world.Provinces.Sum(p => p.Governor.StolenGold);
    }
}
