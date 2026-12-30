using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Everything the player knows about the world. The UI reads only this, never the real values in
    /// ProvinceState and Market. What the governors write may be false, and it is always a little old, because
    /// couriers need time to reach the capital.
    /// </summary>
    public sealed class KnowledgeBase
    {
        private readonly World _world;
        private readonly Country _player;

        // The newest report that has arrived from each province. Sorted, so that the hash is always the same.
        private readonly SortedDictionary<int, ProvinceReport> _reports = new SortedDictionary<int, ProvinceReport>();

        /// <summary>The last monthly report, or null before the first one, which comes on 1 February 1768.</summary>
        public EconomyReport LatestEconomy { get; internal set; }

        /// <summary>The gold in the player's own treasury. Always exact: the player can count it.</summary>
        public long Treasury => _player.Treasury;

        public KnowledgeBase(World world, Country player)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        /// <summary>The newest report from each province, ordered by province id.</summary>
        internal IEnumerable<ProvinceReport> Reports => _reports.Values;

        /// <summary>
        /// The newest report that has arrived from a province. Null if there is none, e.g. for a province of
        /// another country.
        /// </summary>
        public ProvinceReport GetReport(int provinceId)
        {
            return _reports.TryGetValue(provinceId, out var report) ? report : null;
        }

        /// <summary>
        /// The governor of one of the player's own provinces, without what he hides. Null for a province of
        /// another country.
        /// </summary>
        public GovernorInfo GetGovernor(int provinceId)
        {
            if (!_world.TryGetProvince(provinceId, out var province) || province.OwnerId != _player.Id)
                return null;

            var governor = province.Governor;
            return new GovernorInfo(_world.Governors.Names[governor.NameIndex], governor.Loyalty,
                governor.AppointedOn);
        }

        /// <summary>A courier has come. A report that is older than the one already known changes nothing.</summary>
        internal void Receive(ProvinceReport report)
        {
            var known = GetReport(report.ProvinceId);
            if (known == null || known.WrittenOn <= report.WrittenOn)
                _reports[report.ProvinceId] = report;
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
