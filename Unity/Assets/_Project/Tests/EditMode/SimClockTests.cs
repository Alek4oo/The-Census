using System;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class SimClockTests
    {
        private static SimClock ClockAfter(DateTime start, int days)
        {
            var clock = new SimClock(start);
            for (var i = 0; i < days; i++)
                clock.AdvanceDay();
            return clock;
        }

        [Test]
        public void AdvanceDay_31DaysFromJanuary1_IsStartOfFebruary()
        {
            var clock = ClockAfter(new DateTime(1768, 1, 1), 31);

            Assert.That(clock.Date, Is.EqualTo(new DateTime(1768, 2, 1)));
            Assert.That(clock.DayNumber, Is.EqualTo(31));
            Assert.That(clock.IsMonthStart, Is.True);
            Assert.That(clock.IsYearStart, Is.False);
        }

        [Test]
        public void AdvanceDay_LeapYear1768_Has366Days()
        {
            var clock = ClockAfter(new DateTime(1768, 1, 1), 366);

            Assert.That(clock.Date, Is.EqualTo(new DateTime(1769, 1, 1)));
            Assert.That(clock.IsYearStart, Is.True);
        }

        [Test]
        public void AdvanceDay_1800IsNotLeapYear_February28IsFollowedByMarch1()
        {
            var clock = ClockAfter(new DateTime(1800, 2, 28), 1);

            Assert.That(clock.Date, Is.EqualTo(new DateTime(1800, 3, 1)));
        }
    }
}
