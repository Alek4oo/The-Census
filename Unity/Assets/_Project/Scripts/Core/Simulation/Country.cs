using System;

namespace Census.Core.Simulation
{
    /// <summary>A state that owns provinces and has a treasury. For now only the Ottoman Empire.</summary>
    public sealed class Country
    {
        /// <summary>Unique number, starting at 1.</summary>
        public int Id { get; }

        public string Name { get; }

        /// <summary>Gold in the treasury. Whole numbers only; it may go below zero (debt).</summary>
        public long Treasury { get; internal set; }

        /// <summary>What was earned and paid last month. Empty before the first month.</summary>
        public MonthlyBudget LastBudget { get; internal set; } = MonthlyBudget.Empty;

        public Country(int id, string name, long treasury)
        {
            if (id <= 0)
                throw new ArgumentException("Country id must be positive.", nameof(id));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Country name must not be empty.", nameof(name));

            Id = id;
            Name = name;
            Treasury = treasury;
        }

        public override string ToString() => $"{Id} {Name}";
    }
}
