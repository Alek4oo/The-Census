namespace Census.Core.Model
{
    /// <summary>
    /// What is bought and sold on the market. Grain, meat and fish are all sold as Food.
    /// Gold is not here, because it is the money itself.
    /// The names match the "basePrices" keys in economy.json.
    /// </summary>
    public enum Good
    {
        Food,
        Wood,
        Stone
    }
}
