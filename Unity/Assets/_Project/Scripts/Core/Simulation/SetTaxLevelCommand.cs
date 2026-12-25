using System;

namespace Census.Core.Simulation
{
    /// <summary>A country changes the tax level of one of its own provinces.</summary>
    public sealed class SetTaxLevelCommand : ICommand
    {
        /// <summary>The country that gives the order.</summary>
        public int CountryId { get; }

        public int ProvinceId { get; }

        public TaxLevel TaxLevel { get; }

        public SetTaxLevelCommand(int countryId, int provinceId, TaxLevel taxLevel)
        {
            CountryId = countryId;
            ProvinceId = provinceId;
            TaxLevel = taxLevel;
        }

        public CommandResult Validate(World world)
        {
            if (!world.TryGetProvince(ProvinceId, out var province))
                return CommandResult.Fail($"There is no province with id {ProvinceId}.");
            if (province.OwnerId != CountryId)
                return CommandResult.Fail($"{world.Map.GetById(ProvinceId).Name} belongs to another country.");
            // C# allows (TaxLevel)99, so check that the value is a real level.
            if (!Enum.IsDefined(typeof(TaxLevel), TaxLevel))
                return CommandResult.Fail($"Unknown tax level {TaxLevel}.");

            return CommandResult.Ok;
        }

        public void Execute(World world)
        {
            if (world.TryGetProvince(ProvinceId, out var province))
                province.TaxLevel = TaxLevel;
        }
    }
}
