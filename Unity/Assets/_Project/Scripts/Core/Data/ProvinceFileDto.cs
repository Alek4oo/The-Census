using System.Collections.Generic;

namespace Census.Core.Data
{
    /// <summary>The shape of provinces.json, exactly as written in the file.</summary>
    public sealed class ProvinceFileDto
    {
        public int Version { get; set; }
        public List<ProvinceDto> Provinces { get; set; }
    }

    /// <summary>One province as written in provinces.json, before it is checked.</summary>
    public sealed class ProvinceDto
    {
        public int Id { get; set; }
        public string Key { get; set; }
        public string Name { get; set; }
        public string Color { get; set; }
        public string Resource { get; set; }
        public int? Population { get; set; }   // int?, because a missing number would silently become 0
        public int? StationLevel { get; set; }
        public bool IsCapital { get; set; }
        public List<int> Neighbors { get; set; }
    }
}
