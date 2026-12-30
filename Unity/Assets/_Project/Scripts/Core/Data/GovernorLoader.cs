using System.Collections.Generic;
using System.Linq;
using Census.Core.Simulation;
using Newtonsoft.Json;

namespace Census.Core.Data
{
    /// <summary>
    /// Reads governors.json text into a GovernorConfig and checks that every number is there and makes sense.
    /// Takes the text, not a file path, so it can be tested without a disk or Unity.
    /// </summary>
    public static class GovernorLoader
    {
        private const string FileName = "governors.json";

        // The highest honesty and loyalty. The lowest is 0.
        private const int MaxTrait = 100;

        // 1000/1000 is everything: nobody can hide more than all people.
        private const int WholePerMille = 1000;

        /// <summary>
        /// Parses and checks the JSON. Throws DataValidationException listing all problems.
        /// provinceCount is needed because every province must get a governor with a different name.
        /// </summary>
        public static GovernorConfig Load(string json, int provinceCount)
        {
            var errors = new List<string>();

            GovernorFileDto file = null;
            try
            {
                file = JsonConvert.DeserializeObject<GovernorFileDto>(json ?? "");
            }
            catch (JsonException e)
            {
                errors.Add("Invalid JSON: " + e.Message);
            }

            if (file == null)
            {
                if (errors.Count == 0)
                    errors.Add("The file is empty.");
                throw new DataValidationException(FileName, errors);
            }

            var names = ReadNames(file.Names, provinceCount, errors);

            var loyalty = file.StartLoyalty ?? new RangeDto(); // so that both numbers are reported missing
            var loyaltyMin = ReadNumber(loyalty.Min, "startLoyalty.min", MaxTrait, errors);
            var loyaltyMax = ReadNumber(loyalty.Max, "startLoyalty.max", MaxTrait, errors);
            if (loyalty.Min > loyalty.Max) // false if one of them is missing
                errors.Add($"startLoyalty: min {loyaltyMin} is more than max {loyaltyMax}.");

            var honestFrom = ReadNumber(file.HonestFrom, "honestFrom", MaxTrait, errors);
            var disloyalBelow = ReadNumber(file.DisloyalBelow, "disloyalBelow", MaxTrait, errors);
            var perGreed = ReadNumber(file.HiddenPerMillePerGreed, "hiddenPerMillePerGreed", WholePerMille, errors);
            var maxHidden = ReadNumber(file.MaxHiddenPerMille, "maxHiddenPerMille", WholePerMille, errors);
            var populationStep = ReadNumber(file.PopulationStepPerMille, "populationStepPerMille", WholePerMille,
                errors);
            var outputStep = ReadNumber(file.OutputStepPerMille, "outputStepPerMille", WholePerMille, errors);
            // More than a year on the road for one border can only be a mistake.
            var courierDays = ReadNumber(file.CourierDaysPerBorder, "courierDaysPerBorder", 365, errors);
            var spread = ReadNumber(file.StartPopulationSpreadPerMille, "startPopulationSpreadPerMille",
                WholePerMille, errors);

            if (errors.Count > 0)
                throw new DataValidationException(FileName, errors);

            return new GovernorConfig(names, loyaltyMin, loyaltyMax, honestFrom, disloyalBelow, perGreed, maxHidden,
                populationStep, outputStep, courierDays, spread);
        }

        private static List<string> ReadNames(List<string> source, int provinceCount, List<string> errors)
        {
            var names = source ?? new List<string>();
            for (var i = 0; i < names.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i]))
                    errors.Add($"names[{i}]: empty.");
            }

            var real = names.Where(n => !string.IsNullOrWhiteSpace(n));
            foreach (var repeated in real.GroupBy(n => n).Where(g => g.Count() > 1))
                errors.Add($"names: '{repeated.Key}' is there {repeated.Count()} times.");
            if (names.Count < provinceCount)
                errors.Add($"names: {names.Count} names are not enough for {provinceCount} provinces.");
            return names;
        }

        /// <summary>Reads a number from 0 to max.</summary>
        private static int ReadNumber(int? value, string where, int max, List<string> errors)
        {
            if (value == null)
                errors.Add($"{where}: missing.");
            else if (value < 0 || value > max)
                errors.Add($"{where}: {value} is not from 0 to {max}.");
            return value ?? 0;
        }
    }
}
