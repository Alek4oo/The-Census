using System;

namespace Census.Core.Model
{
    public static class ResourceTypeExtensions
    {
        /// <summary>
        /// As what the resource is sold on the market, or null for gold, which is not sold:
        /// it is the money itself and goes straight to the treasury.
        /// </summary>
        public static Good? ToGood(this ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Grain:
                case ResourceType.Meat:
                case ResourceType.Fish:
                    return Good.Food;
                case ResourceType.Wood:
                    return Good.Wood;
                case ResourceType.Stone:
                    return Good.Stone;
                case ResourceType.Gold:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(resource), $"Unknown resource {resource}.");
            }
        }
    }
}
