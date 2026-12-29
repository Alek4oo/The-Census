using System;
using System.Linq;

namespace Census.Core.Simulation
{
    /// <summary>
    /// Every month, after the market and the declarations, each country collects its taxes and pays its expenses.
    /// The provinces pay the full tax, but only the tax for what the governor declared reaches the treasury.
    /// He keeps the rest.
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
                country.LastBudget = Collect(world, country);
                // May go below zero. For now debt has no consequences.
                country.Treasury += country.LastBudget.Balance;
            }
        }

        private static MonthlyBudget Collect(World world, Country country)
        {
            var economy = world.Economy;
            var provinces = world.Provinces.Where(p => p.OwnerId == country.Id).ToArray();
            var taxes = provinces.Select(p => CollectFrom(world, p)).ToArray();

            return new MonthlyBudget(
                productionTax: taxes.Sum(t => t.Production) / 1000,
                headTax: taxes.Sum(t => t.Head) / 1000,
                goldMines: taxes.Sum(t => t.MinedGold) / 1000,
                salaries: provinces.Length * economy.SalaryPerProvince,
                stationUpkeep: provinces.Sum(p => p.Station.Level) * economy.UpkeepPerStationLevel,
                courtAndArmy: economy.CourtAndArmy);
        }

        /// <summary>Returns what reaches the treasury and gives the rest to the governor.</summary>
        private static ProvinceTax CollectFrom(World world, ProvinceState province)
        {
            var declaration = province.LastDeclaration ?? throw new InvalidOperationException(
                $"Province {province.ProvinceId} has declared nothing. DeclarationSystem must run before the budget.");

            var paid = TaxFormula.Calculate(world, province,
                province.Groups.Select(g => g.Size).ToArray(), province.Station.LastOutput);
            var sent = TaxFormula.Calculate(world, province, declaration.GroupSizes, declaration.Output);

            province.Governor.StolenGold += paid.Total - sent.Total;
            return sent;
        }
    }
}
