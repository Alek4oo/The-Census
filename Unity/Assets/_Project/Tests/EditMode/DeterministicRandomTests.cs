using System;
using System.Linq;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class DeterministicRandomTests
    {
        private static int[] Take(ulong seed, int count, int min, int maxExclusive)
        {
            var random = new DeterministicRandom(seed);
            return Enumerable.Range(0, count).Select(_ => random.NextInt(min, maxExclusive)).ToArray();
        }

        [Test]
        public void NextInt_SameSeed_GivesSameSequence()
        {
            Assert.That(Take(7, 100, 0, 1000), Is.EqualTo(Take(7, 100, 0, 1000)));
        }

        [Test]
        public void NextInt_DifferentSeed_GivesDifferentSequence()
        {
            Assert.That(Take(7, 100, 0, 1000), Is.Not.EqualTo(Take(8, 100, 0, 1000)));
        }

        /// <summary>Fails if someone changes the algorithm, which would break old saves and seeds.</summary>
        [Test]
        public void NextInt_Seed42_GivesKnownNumbers()
        {
            Assert.That(Take(42, 5, 0, 100), Is.EqualTo(new[] { 3, 2, 4, 84, 80 }));
        }

        [Test]
        public void NextInt_ManyNumbers_StayInRangeAndReachBothEnds()
        {
            var numbers = Take(1, 10000, -5, 16);

            Assert.That(numbers.Min(), Is.EqualTo(-5));
            Assert.That(numbers.Max(), Is.EqualTo(15));
        }

        [Test]
        public void NextInt_FullIntRange_DoesNotOverflow()
        {
            var numbers = Take(1, 1000, int.MinValue, int.MaxValue);

            Assert.That(numbers.Any(n => n < 0), Is.True);
            Assert.That(numbers.Any(n => n > 0), Is.True);
        }

        [TestCase(0UL)]
        [TestCase(0x9E3779B97F4A7C15UL)] // the one seed that would lead to the forbidden state 0
        public void NextInt_SpecialSeeds_DoNotGetStuck(ulong seed)
        {
            Assert.That(Take(seed, 100, 0, 1000).Distinct().Count(), Is.GreaterThan(50));
        }

        [TestCase(5, 5)]
        [TestCase(5, 4)]
        public void NextInt_EmptyRange_Throws(int min, int maxExclusive)
        {
            var random = new DeterministicRandom(1);

            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(min, maxExclusive));
        }
    }
}
