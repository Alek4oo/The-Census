using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// A country pays to raise the station of one of its own provinces by one level. The gold is taken
    /// at once, but the new level comes only when the work is finished (see StationUpgradeFinished).
    /// </summary>
    public sealed class UpgradeStationCommand : ICommand
    {
        /// <summary>The country that gives the order.</summary>
        public int CountryId { get; }

        public int ProvinceId { get; }

        public UpgradeStationCommand(int countryId, int provinceId)
        {
            CountryId = countryId;
            ProvinceId = provinceId;
        }

        /// <summary>
        /// The price in gold of the next level of the station: the builders, and the wood and stone
        /// at today's prices in the province.
        /// </summary>
        public static long Cost(World world, ProvinceState province)
        {
            var upgrade = world.Economy.StationUpgrade;
            var level = province.Station.Level;
            // Prices are in 1/100 gold.
            var materials = (long)upgrade.WoodPerLevel * level * PriceIn(world, province, Good.Wood)
                + (long)upgrade.StonePerLevel * level * PriceIn(world, province, Good.Stone);
            return (long)upgrade.GoldPerLevel * level + materials / 100;
        }

        private static int PriceIn(World world, ProvinceState province, Good good)
        {
            return world.LocalPrices.Of(province.ProvinceId, good, world.Market[good].Price);
        }

        public CommandResult Validate(World world)
        {
            if (!world.TryGetProvince(ProvinceId, out var province))
                return CommandResult.Fail($"There is no province with id {ProvinceId}.");

            var name = world.Map.GetById(ProvinceId).Name;
            if (province.OwnerId != CountryId || !world.TryGetCountry(CountryId, out var country))
                return CommandResult.Fail($"{name} belongs to another country.");
            if (province.Station.UpgradeDoneDay != null)
                return CommandResult.Fail($"The station in {name} is already being upgraded.");
            if (province.Station.Level >= Province.MaxStationLevel)
                return CommandResult.Fail($"The station in {name} is already at the highest level.");

            var cost = Cost(world, province);
            if (country.Treasury < cost)
                return CommandResult.Fail(
                    $"Not enough gold: the upgrade costs {cost}, but the treasury has {country.Treasury}.");

            return CommandResult.Ok;
        }

        public void Execute(World world)
        {
            if (!world.TryGetProvince(ProvinceId, out var province) ||
                !world.TryGetCountry(CountryId, out var country))
                return;

            var upgrade = world.Economy.StationUpgrade;
            var station = province.Station;

            country.Treasury -= Cost(world, province);

            // The materials are bought together with everything else on the next market day.
            // Market amounts are in 1/1000 of a unit.
            world.Market[Good.Wood].ConstructionDemand += (long)upgrade.WoodPerLevel * station.Level * 1000;
            world.Market[Good.Stone].ConstructionDemand += (long)upgrade.StonePerLevel * station.Level * 1000;

            station.UpgradeDoneDay = world.Clock.DayNumber + upgrade.Days;
            world.Events.Schedule(station.UpgradeDoneDay.Value, new StationUpgradeFinished(ProvinceId));
        }
    }
}
