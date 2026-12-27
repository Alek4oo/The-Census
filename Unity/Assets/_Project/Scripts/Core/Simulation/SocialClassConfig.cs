using System;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>The balance numbers of one social class: how many they are, what they need and what they pay.</summary>
    public sealed class SocialClassConfig
    {
        private readonly int _food;
        private readonly int _wood;
        private readonly int _stone;

        /// <summary>Part of the population at the start, in 1/1000. The four classes add up to 1000.</summary>
        public int SharePerMille { get; }

        /// <summary>Head tax at the normal tax level, in 1/1000 gold per 1000 people per month.</summary>
        public int HeadTax { get; }

        public SocialClassConfig(int sharePerMille, int food, int wood, int stone, int headTax)
        {
            if (sharePerMille < 0 || food < 0 || wood < 0 || stone < 0 || headTax < 0)
                throw new ArgumentException("The numbers of a social class must not be negative.");

            SharePerMille = sharePerMille;
            _food = food;
            _wood = wood;
            _stone = stone;
            HeadTax = headTax;
        }

        /// <summary>
        /// What 1000 people need per month. The same number is the need of one person in 1/1000,
        /// so people * Need is already an amount in thousandths.
        /// </summary>
        public int Need(Good good)
        {
            switch (good)
            {
                case Good.Food: return _food;
                case Good.Wood: return _wood;
                case Good.Stone: return _stone;
                default: throw new ArgumentOutOfRangeException(nameof(good), $"Unknown good {good}.");
            }
        }
    }
}
