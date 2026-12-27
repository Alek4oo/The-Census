using System;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class PriceFormulaTests
    {
        [TestCase(1000, 1000, 100)] // balance: no change
        [TestCase(1200, 1000, 111)] // target 144, a quarter of the way
        [TestCase(1000, 1200, 93)]  // target 69
        [TestCase(1000, 0, 150)]    // nothing to buy: target is the highest price, 300
        [TestCase(0, 1000, 88)]     // nobody buys: target is the lowest price, 50
        [TestCase(0, 0, 88)]
        public void Next_FromTheBasePrice(long demand, long supply, int expected)
        {
            Assert.That(PriceFormula.Next(100, 100, demand, supply), Is.EqualTo(expected));
        }

        [Test]
        public void Next_DoesNotDependOnTheUnit()
        {
            // The same as 1200 and 1000 above, but in amounts that do not fit in an int.
            Assert.That(PriceFormula.Next(100, 100, 12000000000, 10000000000), Is.EqualTo(111));
        }

        [Test]
        public void Next_SameShortageForYears_ApproachesTheTargetAndStops()
        {
            var price = 100;
            for (var month = 0; month < 120; month++)
            {
                var next = PriceFormula.Next(100, price, 1200, 1000);
                Assert.That(next, Is.GreaterThanOrEqualTo(price), "The price must not jump up and down");
                price = next;
            }

            Assert.That(price, Is.InRange(141, 144));
        }

        [Test]
        public void Next_AfterAShortageEnds_ReturnsToTheBasePrice()
        {
            var price = 300;
            for (var month = 0; month < 120; month++)
                price = PriceFormula.Next(100, price, 1000, 1000);

            Assert.That(price, Is.InRange(100, 103));
        }

        /// <summary>A property test: whatever happens, a price inside the limits stays inside.</summary>
        [Test]
        public void Next_10000RandomMonths_NeverLeavesTheLimits()
        {
            var random = new DeterministicRandom(42);
            for (var i = 0; i < 10000; i++)
            {
                var basePrice = random.NextInt(1, 1000);
                var min = PriceFormula.MinPrice(basePrice);
                var max = PriceFormula.MaxPrice(basePrice);
                var current = random.NextInt(min, max + 1);
                var demand = random.NextInt(0, 10000000);
                var supply = random.NextInt(0, 10000000);

                var next = PriceFormula.Next(basePrice, current, demand, supply);

                Assert.That(next, Is.InRange(min, max),
                    $"base {basePrice}, current {current}, demand {demand}, supply {supply}");
            }
        }

        [TestCase(0, 100, 1, 1)]
        [TestCase(100, 0, 1, 1)]
        [TestCase(100, 100, -1, 1)]
        [TestCase(100, 100, 1, -1)]
        public void Next_InvalidNumbers_Throws(int basePrice, int currentPrice, long demand, long supply)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => PriceFormula.Next(basePrice, currentPrice, demand, supply));
        }
    }
}
