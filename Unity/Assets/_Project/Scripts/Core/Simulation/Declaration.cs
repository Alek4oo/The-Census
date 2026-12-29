using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What a governor says about his province in one month: how many people live there and how much was
    /// produced. Immutable, because what was once said does not change when the province does.
    /// </summary>
    public sealed class Declaration
    {
        /// <summary>The declared size of each social class, in the order of the SocialClass enum.</summary>
        public IReadOnlyList<int> GroupSizes { get; }

        /// <summary>The declared output of the station, in 1/1000 of a unit.</summary>
        public long Output { get; }

        /// <summary>All declared people. Each group is rounded on its own, so this is their sum.</summary>
        public int Population => GroupSizes.Sum();

        public Declaration(IEnumerable<int> groupSizes, long output)
        {
            if (groupSizes == null)
                throw new ArgumentNullException(nameof(groupSizes));

            var sizes = groupSizes.ToArray();
            if (sizes.Length != Enum.GetValues(typeof(SocialClass)).Length)
                throw new ArgumentException("There must be one size for each social class.", nameof(groupSizes));

            GroupSizes = Array.AsReadOnly(sizes);
            Output = output;
        }

        /// <summary>
        /// What the governor of this province says now, if it has produced this much: the truth without the part
        /// that he hides.
        /// </summary>
        public static Declaration Of(ProvinceState province, long output)
        {
            var governor = province.Governor;
            return new Declaration(
                province.Groups.Select(g => (int)WithoutHidden(g.Size, governor.HiddenPopulationPerMille)),
                WithoutHidden(output, governor.HiddenOutputPerMille));
        }

        // long, because size * 1000 may not fit in an int. Dividing last keeps the truth exact when nothing is hidden.
        private static long WithoutHidden(long real, int hiddenPerMille) => real * (1000 - hiddenPerMille) / 1000;
    }
}
