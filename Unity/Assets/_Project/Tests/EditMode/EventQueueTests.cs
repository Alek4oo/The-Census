using System;
using System.Collections.Generic;
using Census.Core.Simulation;
using NUnit.Framework;

namespace Census.Core.Tests
{
    public class EventQueueTests
    {
        private sealed class NamedEvent : IScheduledEvent
        {
            public string Name { get; }

            public NamedEvent(string name)
            {
                Name = name;
            }

            public void Apply(World world)
            {
            }
        }

        /// <summary>Takes everything that is due and returns the names in the order they came out.</summary>
        private static List<string> TakeAll(EventQueue queue, int today)
        {
            var names = new List<string>();
            while (queue.TryTakeDue(today, out var e))
                names.Add(((NamedEvent)e).Name);
            return names;
        }

        [Test]
        public void TryTakeDue_BeforeTheDay_ReturnsFalse()
        {
            var queue = new EventQueue();
            queue.Schedule(5, new NamedEvent("report"));

            Assert.That(queue.TryTakeDue(4, out var e), Is.False);
            Assert.That(e, Is.Null);
            Assert.That(queue.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryTakeDue_OnTheDay_ReturnsTheEventOnce()
        {
            var queue = new EventQueue();
            queue.Schedule(5, new NamedEvent("report"));

            Assert.That(TakeAll(queue, 5), Is.EqualTo(new[] { "report" }));
            Assert.That(queue.TryTakeDue(5, out _), Is.False);
            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        public void TryTakeDue_EarlierDayComesFirst()
        {
            var queue = new EventQueue();
            queue.Schedule(5, new NamedEvent("later"));
            queue.Schedule(3, new NamedEvent("sooner"));

            Assert.That(TakeAll(queue, 10), Is.EqualTo(new[] { "sooner", "later" }));
        }

        [Test]
        public void TryTakeDue_SameDay_KeepsTheOrderOfAdding()
        {
            var queue = new EventQueue();
            foreach (var name in new[] { "a", "b", "c", "d" })
                queue.Schedule(5, new NamedEvent(name));

            Assert.That(TakeAll(queue, 5), Is.EqualTo(new[] { "a", "b", "c", "d" }));
        }

        [Test]
        public void TryTakeDue_LeavesFutureEventsInTheQueue()
        {
            var queue = new EventQueue();
            queue.Schedule(5, new NamedEvent("today"));
            queue.Schedule(6, new NamedEvent("tomorrow"));

            Assert.That(TakeAll(queue, 5), Is.EqualTo(new[] { "today" }));
            Assert.That(queue.Count, Is.EqualTo(1));
        }

        [Test]
        public void Schedule_InvalidArguments_Throws()
        {
            var queue = new EventQueue();

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Schedule(-1, new NamedEvent("x")));
            Assert.Throws<ArgumentNullException>(() => queue.Schedule(1, null));
        }
    }
}
