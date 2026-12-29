using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// A letter to the capital about one province. Immutable: it says how things were on the day on which it was
    /// written, and by the time it arrives they may be different.
    /// </summary>
    public sealed class ProvinceReport
    {
        public int ProvinceId { get; }

        public ReportSource Source { get; }

        public DateTime WrittenOn { get; }

        /// <summary>The day on which it reaches the capital.</summary>
        public DateTime ArrivesOn { get; }

        /// <summary>The people and the output, as the author says they are.</summary>
        public Declaration Declaration { get; }

        /// <summary>
        /// What the province sent to the treasury this month, in 1/1000 gold. This part is always true.
        /// </summary>
        public long TaxSent { get; }

        public ProvinceReport(int provinceId, ReportSource source, DateTime writtenOn, DateTime arrivesOn,
            Declaration declaration, long taxSent)
        {
            if (arrivesOn < writtenOn)
                throw new ArgumentException("A report cannot arrive before it is written.", nameof(arrivesOn));

            ProvinceId = provinceId;
            Source = source;
            WrittenOn = writtenOn;
            ArrivesOn = arrivesOn;
            Declaration = declaration ?? throw new ArgumentNullException(nameof(declaration));
            TaxSent = taxSent;
        }
    }
}
