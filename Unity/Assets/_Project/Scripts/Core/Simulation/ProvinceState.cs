using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Everything about one province that changes during the game. The fixed facts (name, resource,
    /// neighbours) are in Model.Province with the same id.
    /// These are the REAL values. The UI must never show them; it will read the KnowledgeBase,
    /// which holds what the player has been told.
    /// </summary>
    public sealed class ProvinceState
    {
        /// <summary>YieldPerMille in a normal year.</summary>
        public const int NormalYield = 1000;

        /// <summary>Id of the Model.Province this state belongs to.</summary>
        public int ProvinceId { get; }

        /// <summary>Id of the Country that owns the province.</summary>
        public int OwnerId { get; internal set; }

        /// <summary>One group for each social class, always in the order of the SocialClass enum.</summary>
        public IReadOnlyList<PopGroup> Groups { get; }

        /// <summary>All people in the province. To change it, change the size of a group.</summary>
        public int Population => Groups.Sum(g => g.Size);

        public Station Station { get; }

        /// <summary>
        /// How much the fields, forests or mines give this year, in 1/1000 of a normal year. HarvestSystem
        /// decides it.
        /// </summary>
        public int YieldPerMille { get; internal set; } = NormalYield;

        public TaxLevel TaxLevel { get; internal set; }

        /// <summary>Who rules the province. Never null.</summary>
        public Governor Governor { get; internal set; }

        /// <summary>
        /// What the governor said about the last month, or null before the first one. Not the truth, but not for
        /// the UI either: the player learns it when the report reaches the capital.
        /// </summary>
        public Declaration LastDeclaration { get; internal set; }

        /// <summary>Throws ArgumentException if there is not exactly one group for each social class.</summary>
        public ProvinceState(int provinceId, int ownerId, IEnumerable<PopGroup> groups, int stationLevel,
            Governor governor, TaxLevel taxLevel = TaxLevel.Normal)
        {
            if (groups == null)
                throw new ArgumentNullException(nameof(groups));

            var ordered = groups.OrderBy(g => g.Class).ToArray();
            var classes = Enum.GetValues(typeof(SocialClass)).Cast<SocialClass>();
            if (!ordered.Select(g => g.Class).SequenceEqual(classes))
                throw new ArgumentException($"Province {provinceId} must have one group for each social class.",
                    nameof(groups));

            Governor = governor ?? throw new ArgumentNullException(nameof(governor));
            ProvinceId = provinceId;
            OwnerId = ownerId;
            Groups = Array.AsReadOnly(ordered);
            Station = new Station(stationLevel);
            TaxLevel = taxLevel;
        }
    }
}
