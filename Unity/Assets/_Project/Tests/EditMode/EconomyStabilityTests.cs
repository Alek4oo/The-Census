using System.Linq;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    /// <summary>
    /// Plays the real game for 20 years without a player, with 20 different seeds. The economy must keep itself
    /// in balance: no price, group or population may run away. The limits are wide on purpose, so that
    /// small changes of the balance in economy.json do not break the tests.
    /// </summary>
    public class EconomyStabilityTests
    {
        private const int EndYear = 1788;

        [Test]
        public void TwentyYears_NothingRunsAway([Range(1, 20)] int seed)
        {
            var simulation = RealGame.Create((ulong)seed);
            var world = simulation.World;

            while (world.Clock.Date.Year < EndYear)
            {
                simulation.AdvanceDay();
                if (world.Clock.IsMonthStart)
                    CheckMonth(world);
            }
        }

        private static void CheckMonth(World world)
        {
            var date = world.Clock.Date.ToString("yyyy-MM");

            foreach (var good in world.Market.Goods)
            {
                var basePrice = world.Economy.BasePrice(good.Good);
                Assert.That(good.Price, Is.InRange(basePrice / 2, basePrice * 3), $"{date}: price of {good.Good}");
            }

            Assert.That(world.Provinces.SelectMany(p => p.Groups).Min(g => g.Size), Is.GreaterThanOrEqualTo(0),
                $"{date}: the smallest group");
            Assert.That(world.Provinces.Sum(p => p.Population), Is.InRange(300000, 450000), $"{date}: population");
        }

        [Test]
        public void TwentyYears_SameSeed_GivesTheSameWorld([Values(1, 2, 3)] int seed)
        {
            Assert.That(HashAfterTwentyYears(seed), Is.EqualTo(HashAfterTwentyYears(seed)));
        }

        private static ulong HashAfterTwentyYears(int seed)
        {
            var simulation = RealGame.Create((ulong)seed);
            while (simulation.World.Clock.Date.Year < EndYear)
                simulation.AdvanceDay();
            return StateHasher.Hash(simulation.World);
        }
    }
}
