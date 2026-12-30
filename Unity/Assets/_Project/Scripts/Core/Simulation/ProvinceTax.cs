namespace Census.Core.Simulation
{
    /// <summary>
    /// What one province pays in one month, line by line, in 1/1000 gold. Whole gold would lose the small
    /// amounts, and small thefts with them.
    /// </summary>
    public readonly struct ProvinceTax
    {
        /// <summary>A part of the value of what the station produced.</summary>
        public long Production { get; }

        /// <summary>Paid by people for themselves.</summary>
        public long Head { get; }

        /// <summary>The gold of a mine. It is no tax, but goes the same way to the treasury.</summary>
        public long MinedGold { get; }

        public long Total => Production + Head + MinedGold;

        public ProvinceTax(long production, long head, long minedGold)
        {
            Production = production;
            Head = head;
            MinedGold = minedGold;
        }
    }
}
