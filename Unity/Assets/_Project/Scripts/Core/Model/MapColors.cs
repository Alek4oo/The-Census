namespace Census.Core.Model
{
    /// <summary>Colours on the province ID map that are not provinces and cannot be clicked.</summary>
    public static class MapColors
    {
        /// <summary>Sea and lakes.</summary>
        public const int Sea = 0x000000;

        /// <summary>Land outside the playable area (foreign states, out of scope).</summary>
        public const int Foreign = 0x808080;

        public static bool IsReserved(int colorKey) => colorKey == Sea || colorKey == Foreign;
    }
}
