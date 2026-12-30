using System.Collections.Generic;

namespace Census.Core.Data
{
    /// <summary>
    /// The shape of governors.json, exactly as written in the file. The numbers are int?, because a missing
    /// number would otherwise silently become 0.
    /// </summary>
    public sealed class GovernorFileDto
    {
        public int Version { get; set; }
        public List<string> Names { get; set; }
        public RangeDto StartLoyalty { get; set; }
        public int? HonestFrom { get; set; }
        public int? DisloyalBelow { get; set; }
        public int? HiddenPerMillePerGreed { get; set; }
        public int? MaxHiddenPerMille { get; set; }
        public int? PopulationStepPerMille { get; set; }
        public int? OutputStepPerMille { get; set; }
        public int? CourierDaysPerBorder { get; set; }
        public int? StartPopulationSpreadPerMille { get; set; }
    }

    /// <summary>The lowest and the highest allowed value, both included, before they are checked.</summary>
    public sealed class RangeDto
    {
        public int? Min { get; set; }
        public int? Max { get; set; }
    }
}
