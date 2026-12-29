using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// How much of the truth a governor wants to hide. Honesty decides whether he lies at all; low loyalty only
    /// makes the lie bigger, up to two times. So a loyal governor can lie and a disloyal one can be honest.
    /// </summary>
    public static class LieFormula
    {
        // The lie about the output is this many percent of the lie about the people.
        private const int MinOutputPercent = 80;
        private const int MaxOutputPercent = 120;

        /// <summary>
        /// The part of the people that a governor with this character hides, in 1/1000:
        ///   greed  = honestFrom - honesty
        ///   hidden = greed * hiddenPerMillePerGreed * (100 + 2 * (disloyalBelow - loyalty)) / 100
        /// A negative difference counts as 0 and the result is never above maxHiddenPerMille.
        /// </summary>
        public static int HiddenPerMille(int honesty, int loyalty, GovernorConfig config)
        {
            var greed = Math.Max(0, config.HonestFrom - honesty);
            var percent = 100 + 2 * Math.Max(0, config.DisloyalBelow - loyalty);
            return Math.Min(config.MaxHiddenPerMille, greed * config.HiddenPerMillePerGreed * percent / 100);
        }

        /// <summary>
        /// The part of the output that a governor hides, in 1/1000, if he hides this part of the people. The two
        /// are close but not equal, otherwise finding one of them would give the other for free.
        /// Always takes one random number, even for an honest governor, so that the order never changes.
        /// </summary>
        public static int HiddenOutputPerMille(int hiddenPopulationPerMille, GovernorConfig config,
            DeterministicRandom random)
        {
            var percent = random.NextInt(MinOutputPercent, MaxOutputPercent + 1);
            // 120% of the biggest lie would be above the limit.
            return Math.Min(config.MaxHiddenPerMille, hiddenPopulationPerMille * percent / 100);
        }
    }
}
