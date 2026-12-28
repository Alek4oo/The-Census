using System;
using System.Collections.Generic;
using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// The rules for the governors of the provinces, read from governors.json (see Data.GovernorLoader).
    /// Immutable: the governors themselves change during the game, these numbers do not.
    /// </summary>
    public sealed class GovernorConfig
    {
        /// <summary>The names to choose from. Each is used once, so there is at least one for every province.</summary>
        public IReadOnlyList<string> Names { get; }

        /// <summary>The lowest loyalty of a governor at the start of the game, from 0 to 100.</summary>
        public int StartLoyaltyMin { get; }

        /// <summary>The highest loyalty of a governor at the start of the game (included).</summary>
        public int StartLoyaltyMax { get; }

        /// <summary>A governor with this honesty or more hides nothing. Honesty is from 0 to 100.</summary>
        public int HonestFrom { get; }

        /// <summary>A dishonest governor with less loyalty than this hides even more.</summary>
        public int DisloyalBelow { get; }

        /// <summary>How much is hidden, in 1/1000, for each point of honesty below HonestFrom.</summary>
        public int HiddenPerMillePerGreed { get; }

        /// <summary>Nobody hides more than this part of the truth, in 1/1000.</summary>
        public int MaxHiddenPerMille { get; }

        /// <summary>By how much the hidden part of the population can change in one year, in 1/1000.</summary>
        public int PopulationStepPerMille { get; }

        /// <summary>By how much the hidden part of the output can change in one year, in 1/1000.</summary>
        public int OutputStepPerMille { get; }

        /// <summary>How many days a report travels for each border between the province and the capital.</summary>
        public int CourierDaysPerBorder { get; }

        /// <summary>
        /// By how much the real starting population of a province may differ from provinces.json, up or down,
        /// in 1/1000. It makes the truth different in every new game.
        /// </summary>
        public int StartPopulationSpreadPerMille { get; }

        public GovernorConfig(IEnumerable<string> names, int startLoyaltyMin, int startLoyaltyMax, int honestFrom,
            int disloyalBelow, int hiddenPerMillePerGreed, int maxHiddenPerMille, int populationStepPerMille,
            int outputStepPerMille, int courierDaysPerBorder, int startPopulationSpreadPerMille)
        {
            if (names == null)
                throw new ArgumentNullException(nameof(names));
            if (startLoyaltyMin > startLoyaltyMax)
                throw new ArgumentException("The lowest loyalty must not be above the highest.",
                    nameof(startLoyaltyMin));

            Names = Array.AsReadOnly(names.ToArray());
            StartLoyaltyMin = startLoyaltyMin;
            StartLoyaltyMax = startLoyaltyMax;
            HonestFrom = honestFrom;
            DisloyalBelow = disloyalBelow;
            HiddenPerMillePerGreed = hiddenPerMillePerGreed;
            MaxHiddenPerMille = maxHiddenPerMille;
            PopulationStepPerMille = populationStepPerMille;
            OutputStepPerMille = outputStepPerMille;
            CourierDaysPerBorder = courierDaysPerBorder;
            StartPopulationSpreadPerMille = startPopulationSpreadPerMille;
        }
    }
}
