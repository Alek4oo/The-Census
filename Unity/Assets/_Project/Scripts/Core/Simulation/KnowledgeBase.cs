using System;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Everything the player knows about the world. The UI reads only this, never the real values in
    /// ProvinceState and Market. For now the reports are honest; later the governors will change the numbers
    /// on their way here, and the UI will not notice.
    /// </summary>
    public sealed class KnowledgeBase
    {
        private readonly Country _player;

        /// <summary>The last monthly report, or null before the first one, which comes on 1 February 1768.</summary>
        public EconomyReport LatestEconomy { get; internal set; }

        /// <summary>The gold in the player's own treasury. Always exact: the player can count it.</summary>
        public long Treasury => _player.Treasury;

        public KnowledgeBase(Country player)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }
    }
}
