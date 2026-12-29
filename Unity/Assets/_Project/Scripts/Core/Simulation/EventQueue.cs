using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Events waiting for their day (SimClock.DayNumber). Earlier days come out first; events for
    /// the same day come out in the order they were added, so every run is the same.
    /// </summary>
    public sealed class EventQueue
    {
        // Sorted by day. A day is removed as soon as its last event is taken, so no queue here is empty.
        private readonly SortedDictionary<int, Queue<IScheduledEvent>> _byDay =
            new SortedDictionary<int, Queue<IScheduledEvent>>();

        /// <summary>How many events are still waiting.</summary>
        public int Count { get; private set; }

        /// <summary>The waiting events with their days, in the order in which they will happen.</summary>
        internal IEnumerable<(int Day, IScheduledEvent Event)> Waiting =>
            _byDay.SelectMany(day => day.Value.Select(e => (day.Key, e)));

        /// <summary>Internal, so the Unity layer cannot add events; it must use commands.</summary>
        internal void Schedule(int day, IScheduledEvent scheduledEvent)
        {
            if (day < 0)
                throw new ArgumentOutOfRangeException(nameof(day), "Day must not be negative.");
            if (scheduledEvent == null)
                throw new ArgumentNullException(nameof(scheduledEvent));

            if (!_byDay.TryGetValue(day, out var events))
            {
                events = new Queue<IScheduledEvent>();
                _byDay.Add(day, events);
            }
            events.Enqueue(scheduledEvent);
            Count++;
        }

        /// <summary>
        /// Takes out the next event whose day has come (today or earlier). Returns false if there is none.
        /// Call it in a loop to get all events for today.
        /// </summary>
        internal bool TryTakeDue(int today, out IScheduledEvent scheduledEvent)
        {
            scheduledEvent = null;
            if (Count == 0)
                return false;

            var first = _byDay.First(); // the earliest day
            if (first.Key > today)
                return false;

            scheduledEvent = first.Value.Dequeue();
            Count--;
            if (first.Value.Count == 0)
                _byDay.Remove(first.Key);
            return true;
        }
    }
}
