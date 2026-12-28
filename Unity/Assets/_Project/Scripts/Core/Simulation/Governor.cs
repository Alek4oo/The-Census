using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The man who rules a province for the sultan and reports what happens in it. Loyalty is shown to the
    /// player; honesty and everything he hides are not. The UI must never show them.
    /// </summary>
    public sealed class Governor
    {
        /// <summary>The highest honesty and loyalty. The lowest is 0.</summary>
        public const int MaxTrait = 100;

        /// <summary>Which of GovernorConfig.Names is his. A number is easier to hash and to save than a text.</summary>
        public int NameIndex { get; }

        /// <summary>
        /// Hidden. From 0 (takes all he can) to 100. It is his character, so it never changes; a more honest
        /// governor can only be a new one.
        /// </summary>
        public int Honesty { get; }

        /// <summary>Visible. From 0 (ready to rebel) to 100. Loyal does not mean honest.</summary>
        public int Loyalty { get; internal set; }

        /// <summary>The first day on which he ruled this province.</summary>
        public DateTime AppointedOn { get; }

        /// <summary>Hidden. The part of the people that he does not report, in 1/1000.</summary>
        public int HiddenPopulationPerMille { get; internal set; }

        /// <summary>Hidden. The part of the output that he does not report, in 1/1000.</summary>
        public int HiddenOutputPerMille { get; internal set; }

        /// <summary>Hidden. All the taxes he has kept for himself so far, in 1/1000 gold.</summary>
        public long StolenGold { get; internal set; }

        public Governor(int nameIndex, int honesty, int loyalty, DateTime appointedOn)
        {
            if (nameIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(nameIndex), "Must not be negative.");
            if (honesty < 0 || honesty > MaxTrait)
                throw new ArgumentOutOfRangeException(nameof(honesty), $"Must be from 0 to {MaxTrait}.");
            if (loyalty < 0 || loyalty > MaxTrait)
                throw new ArgumentOutOfRangeException(nameof(loyalty), $"Must be from 0 to {MaxTrait}.");

            NameIndex = nameIndex;
            Honesty = honesty;
            Loyalty = loyalty;
            AppointedOn = appointedOn;
        }
    }
}
