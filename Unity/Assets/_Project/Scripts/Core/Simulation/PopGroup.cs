using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The people of one social class in one province (GDD, section 4). People are never simulated
    /// one by one, only as such groups. The size is the REAL one; the UI must not show it.
    /// </summary>
    public sealed class PopGroup
    {
        public SocialClass Class { get; }

        /// <summary>How many people there are in the group.</summary>
        public int Size { get; internal set; }

        /// <summary>
        /// How well the need for food was met this year: each month adds from 0 (nothing) to 1000 (all).
        /// Yearly growth reads the average and starts again from 0.
        /// </summary>
        public int FoodSum { get; internal set; }

        /// <summary>The same as FoodSum, for the everyday need, which is wood.</summary>
        public int ComfortSum { get; internal set; }

        public PopGroup(SocialClass socialClass, int size)
        {
            if (!Enum.IsDefined(typeof(SocialClass), socialClass))
                throw new ArgumentOutOfRangeException(nameof(socialClass), $"Unknown class {socialClass}.");
            if (size < 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Size must not be negative.");

            Class = socialClass;
            Size = size;
        }

        /// <summary>
        /// Divides a population into the four classes by their shares in economy.json. The people left
        /// over from rounding become peasants, so the groups always add up to the whole population.
        /// </summary>
        public static PopGroup[] Split(int population, EconomyConfig economy)
        {
            if (population < 0)
                throw new ArgumentOutOfRangeException(nameof(population), "Population must not be negative.");
            if (economy == null)
                throw new ArgumentNullException(nameof(economy));

            var groups = Enum.GetValues(typeof(SocialClass)).Cast<SocialClass>()
                // long, because population * share may not fit in an int.
                .Select(c => new PopGroup(c, (int)((long)population * economy.Class(c).SharePerMille / 1000)))
                .ToArray();

            var leftOver = population - groups.Sum(g => g.Size);
            groups.Single(g => g.Class == SocialClass.Peasants).Size += leftOver;
            return groups;
        }

        public override string ToString() => $"{Size} {Class}";
    }
}
