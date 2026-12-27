using System;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Everything the player knows about the world. The UI reads only this, never the real values in
    /// ProvinceState and Market. For now the reports are honest; later the governors will change the numbers
    /// on their way here, and the UI will not notice.
    /// </summary>
    public sealed class KnowledgeBase
    {
        private readonly World _world;
        private readonly Country _player;

        /// <summary>The last monthly report, or null before the first one, which comes on 1 February 1768.</summary>
        public EconomyReport LatestEconomy { get; internal set; }

        /// <summary>The gold in the player's own treasury. Always exact: the player can count it.</summary>
        public long Treasury => _player.Treasury;

        public KnowledgeBase(World world, Country player)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        /// <summary>
        /// The tax and the station of one of the player's own provinces, as they are now. Null for a province
        /// of another country. Always exact, because these are the player's own orders.
        /// </summary>
        public ProvinceOrders GetOrders(int provinceId)
        {
            if (!_world.TryGetProvince(provinceId, out var province) || province.OwnerId != _player.Id)
                return null;

            var station = province.Station;
            var doneDate = station.UpgradeDoneDay == null
                ? (DateTime?)null
                : _world.Clock.Date.AddDays(station.UpgradeDoneDay.Value - _world.Clock.DayNumber);
            var cost = station.Level < Province.MaxStationLevel
                ? UpgradeStationCommand.Cost(_world, province)
                : (long?)null;
            return new ProvinceOrders(province.TaxLevel, station.Level, doneDate, cost);
        }

        /// <summary>
        /// What buyers in a province pay for one unit, in 1/100 gold, by the last monthly report.
        /// Null before the first report.
        /// </summary>
        public int? GetLocalPrice(int provinceId, Good good)
        {
            if (LatestEconomy == null)
                return null;
            return _world.LocalPrices.Of(provinceId, good, LatestEconomy.Goods.Single(g => g.Good == good).Price);
        }
    }
}
