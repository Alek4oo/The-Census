using System.Collections.Generic;

namespace Census.Core.Data
{
    /// <summary>
    /// The shape of economy.json, exactly as written in the file. The numbers are int?, because a missing
    /// number would otherwise silently become 0.
    /// </summary>
    public sealed class EconomyFileDto
    {
        public int Version { get; set; }
        public Dictionary<string, int?> BasePrices { get; set; }
        public Dictionary<string, int?> OutputPer1000Workers { get; set; }
        public int? JobsPerStationLevel { get; set; }
        public Dictionary<string, SocialClassDto> Classes { get; set; }
        public int? ProductionTaxPerMille { get; set; }
        public Dictionary<string, int?> TaxLevelPerMille { get; set; }
        public int? SalaryPerProvince { get; set; }
        public int? UpkeepPerStationLevel { get; set; }
        public int? CourtAndArmy { get; set; }
        public StationUpgradeDto StationUpgrade { get; set; }
        public List<int?> LocalPricePerMille { get; set; }
    }

    /// <summary>The cost of a station upgrade as written in economy.json, before it is checked.</summary>
    public sealed class StationUpgradeDto
    {
        public int? GoldPerLevel { get; set; }
        public int? WoodPerLevel { get; set; }
        public int? StonePerLevel { get; set; }
        public int? Days { get; set; }
    }

    /// <summary>One social class as written in economy.json, before it is checked.</summary>
    public sealed class SocialClassDto
    {
        public int? SharePerMille { get; set; }
        public int? Food { get; set; }
        public int? Wood { get; set; }
        public int? Stone { get; set; }
        public int? HeadTax { get; set; }
    }
}
