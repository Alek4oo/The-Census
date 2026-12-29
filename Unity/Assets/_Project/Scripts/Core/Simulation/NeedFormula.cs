using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What the people of one province need in one month. The market uses it with the real people and the monthly
    /// table with the reported ones.
    /// </summary>
    public static class NeedFormula
    {
        /// <summary>
        /// In 1/1000 of a unit. The sizes of the groups are in the order of the SocialClass enum.
        /// </summary>
        public static long Calculate(EconomyConfig economy, IReadOnlyList<int> groupSizes, Good good)
        {
            // Size * Need is already in 1/1000 of a unit. long, because the sum may not fit in an int.
            return groupSizes.Select((size, i) => (long)size * economy.Class((SocialClass)i).Need(good)).Sum();
        }
    }
}
