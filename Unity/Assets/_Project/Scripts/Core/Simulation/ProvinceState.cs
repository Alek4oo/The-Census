using System;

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
        /// <summary>Id of the Model.Province this state belongs to.</summary>
        public int ProvinceId { get; }

        /// <summary>Id of the Country that owns the province.</summary>
        public int OwnerId { get; internal set; }

        public int Population { get; internal set; }

        public TaxLevel TaxLevel { get; internal set; }

        public ProvinceState(int provinceId, int ownerId, int population, TaxLevel taxLevel = TaxLevel.Normal)
        {
            if (population < 0)
                throw new ArgumentOutOfRangeException(nameof(population), "Population must not be negative.");

            ProvinceId = provinceId;
            OwnerId = ownerId;
            Population = population;
            TaxLevel = taxLevel;
        }
    }
}
