using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month, after the market, each country collects its taxes and pays its expenses.
    /// Income is added up in 1/1000 gold and rounded down to whole gold only at the end, once for each line.
    /// Rounding in every province would lose a little gold 33 times.
    /// </summary>
    public sealed class BudgetSystem : ISimulationSystem
    {
        public TickRate Rate => TickRate.Monthly;

        public void Tick(World world)
        {
            foreach (var country in world.Countries)
            {
                country.LastBudget = Calculate(world, country);
                // May go below zero. For now debt has no consequences.
                country.Treasury += country.LastBudget.Balance;
            }
        }

        private static MonthlyBudget Calculate(World world, Country country)
        {
            var economy = world.Economy;
            var provinces = world.Provinces.Where(p => p.OwnerId == country.Id).ToArray();

            return new MonthlyBudget(
                productionTax: provinces.Sum(p => ProductionTax(world, p)) / 1000,
                headTax: provinces.Sum(p => HeadTax(p, economy)) / 1000,
                goldMines: provinces.Sum(p => MinedGold(world, p)) / 1000,
                salaries: provinces.Length * economy.SalaryPerProvince,
                stationUpkeep: provinces.Sum(p => p.Station.Level) * economy.UpkeepPerStationLevel,
                courtAndArmy: economy.CourtAndArmy);
        }

        /// <summary>In 1/1000 gold. Gold mines do not pay it, because all their gold is taken anyway.</summary>
        private static long ProductionTax(World world, ProvinceState province)
        {
            var good = GoodOf(world, province);
            if (good == null)
                return 0;

            // Output is in 1/1000 of a unit and the price in 1/100 gold, so the value is in 1/1000 gold.
            var value = province.Station.LastOutput * world.Market[good.Value].Price / 100;
            var tax = value * world.Economy.ProductionTaxPerMille / 1000;
            return tax * world.Economy.TaxLevelPerMille(province.TaxLevel) / 1000;
        }

        /// <summary>In 1/1000 gold.</summary>
        private static long HeadTax(ProvinceState province, EconomyConfig economy)
        {
            // HeadTax is for 1000 people. long, because the sum may not fit in an int.
            var tax = province.Groups.Sum(g => (long)g.Size * economy.Class(g.Class).HeadTax) / 1000;
            return tax * economy.TaxLevelPerMille(province.TaxLevel) / 1000;
        }

        /// <summary>In 1/1000 gold. The tax level does not change it: the mines belong to the state.</summary>
        private static long MinedGold(World world, ProvinceState province)
        {
            return GoodOf(world, province) == null ? province.Station.LastOutput : 0;
        }

        /// <summary>What the province sells on the market, or null if it is a gold mine.</summary>
        private static Good? GoodOf(World world, ProvinceState province)
        {
            return world.Map.GetById(province.ProvinceId).Resource.ToGood();
        }
    }
}
