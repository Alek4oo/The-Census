using System;
using System.Collections.Generic;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class TimeControllerTests
    {
        private static TimeController Running(GameSpeed speed)
        {
            var time = new TimeController();
            time.SetSpeed(speed);
            time.TogglePause();
            return time;
        }

        [Test]
        public void NewGame_IsPausedAndNoDaysPass()
        {
            var time = new TimeController();

            Assert.That(time.IsPaused, Is.True);
            Assert.That(time.Update(10), Is.EqualTo(0));
        }

        [Test]
        public void Update_AddsUpPartsOfADay()
        {
            var time = Running(GameSpeed.Slow); // 2 days per second

            Assert.That(time.Update(0.25), Is.EqualTo(0)); // half a day
            Assert.That(time.Update(0.25), Is.EqualTo(1)); // the other half
            Assert.That(time.Update(0.25), Is.EqualTo(0));
        }

        [TestCase(GameSpeed.Slow, 20)]
        [TestCase(GameSpeed.Normal, 50)]
        [TestCase(GameSpeed.Fast, 150)]
        public void Update_TenSecondsOfFrames_GivesDaysForTheSpeed(GameSpeed speed, int expectedDays)
        {
            var time = Running(speed);
            var days = 0;
            for (var frame = 0; frame < 640; frame++)
                days += time.Update(1.0 / 64); // 64 frames per second; 1/64 has no rounding error

            Assert.That(days, Is.EqualTo(expectedDays));
        }

        [Test]
        public void Update_AfterAFreeze_GivesAtMostTheLimitAndForgetsTheRest()
        {
            var time = Running(GameSpeed.Fast);

            Assert.That(time.Update(60), Is.EqualTo(TimeController.MaxDaysPerUpdate));
            Assert.That(time.Update(0), Is.EqualTo(0));
        }

        [Test]
        public void TogglePause_StopsAndContinues()
        {
            var time = Running(GameSpeed.Slow);

            time.TogglePause();
            Assert.That(time.Update(1), Is.EqualTo(0));

            time.TogglePause();
            Assert.That(time.Update(1), Is.EqualTo(2));
        }

        [Test]
        public void SetSpeed_WhilePaused_StaysPaused()
        {
            var time = new TimeController();

            time.SetSpeed(GameSpeed.Fast);

            Assert.That(time.IsPaused, Is.True);
            Assert.That(time.Speed, Is.EqualTo(GameSpeed.Fast));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            var time = new TimeController();

            Assert.Throws<ArgumentOutOfRangeException>(() => time.SetSpeed((GameSpeed)3));
            Assert.Throws<ArgumentOutOfRangeException>(() => time.Update(-1));
        }

        [Test]
        public void Changed_IsRaisedAfterPauseAndSpeedChange()
        {
            var time = new TimeController();
            var seen = new List<string>();
            time.Changed += () => seen.Add($"{time.IsPaused} {time.Speed}");

            time.TogglePause();
            time.SetSpeed(GameSpeed.Fast);

            Assert.That(seen, Is.EqualTo(new[] { "False Slow", "False Fast" }));
        }

        [Test]
        public void Changed_IsNotRaisedByPassingTime()
        {
            var time = new TimeController();
            time.TogglePause();
            var raised = 0;
            time.Changed += () => raised++;

            time.Update(1.0);

            Assert.That(raised, Is.EqualTo(0));
        }
    }
}
