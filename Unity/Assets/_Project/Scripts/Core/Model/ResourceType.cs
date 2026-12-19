namespace Census.Core.Model
{
    /// <summary>
    /// The single resource a province produces (GDD, section 3).
    /// The names match the "resource" values in provinces.json.
    /// </summary>
    public enum ResourceType
    {
        Grain,
        Meat,
        Fish,
        Wood,
        Stone,
        Gold
    }
}
