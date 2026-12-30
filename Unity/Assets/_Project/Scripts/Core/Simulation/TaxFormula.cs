using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;

namespace Census.Core.Simulation
{
    /// <summary>
    /// What one province pays in one month. BudgetSystem uses the same formula twice: with the truth and with
    /// what the governor declared. The difference is what he keeps.
    /// </summary>
    public static class TaxFormula
    {
        /// <summary>
        /// The tax for these people (in the order of the SocialClass enum) and this output (in 1/1000 of a unit),
        /// at the market price of today and the tax level of the province.
        /// </summary>
        public static ProvinceTax Calculate(World world, ProvinceState province, IReadOnlyList<int> groupSizes,
            long output)
        {
            var economy = world.Economy;
            var levelPerMille = economy.TaxLevelPerMille(province.TaxLevel);
            var head = HeadTax(groupSizes, economy) * levelPerMille / 1000;

            var good = world.Map.GetById(province.ProvinceId).Resource.ToGood();
            // Mines pay no production tax, because all their gold is taken. The tax level does not change it:
            // the mines belong to the state.
            if (good == null)
                return new ProvinceTax(0, head, output);

            // Output is in 1/1000 of a unit and the price in 1/100 gold, so the value is in 1/1000 gold.
            var value = output * world.Market[good.Value].Price / 100;
            var production = value * economy.ProductionTaxPerMille / 1000 * levelPerMille / 1000;
            return new ProvinceTax(production, head, 0);
        }

        /// <summary>What reaches the treasury: the tax for what the governor declared.</summary>
        public static ProvinceTax Sent(World world, ProvinceState province, Declaration declaration)
        {
            return Calculate(world, province, declaration.GroupSizes, declaration.Output);
        }

        /// <summary>In 1/1000 gold, at the normal tax level.</summary>
        private static long HeadTax(IReadOnlyList<int> groupSizes, EconomyConfig economy)
        {
            // The HeadTax of a class is for 1000 people. long, because the sum may not fit in an int.
            return groupSizes.Select((size, i) => (long)size * economy.Class((SocialClass)i).HeadTax).Sum() / 1000;
        }
    }
}
