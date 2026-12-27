using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Census.Core.Simulation;
using Newtonsoft.Json;

namespace Census.Core.Data
{
    /// <summary>
    /// Reads economy.json text into an EconomyConfig and checks that every number is there and makes sense.
    /// Takes the text, not a file path, so it can be tested without a disk or Unity.
    /// </summary>
    public static class EconomyLoader
    {
        private const string FileName = "economy.json";

        /// <summary>Parses and checks the JSON. Throws DataValidationException listing all problems.</summary>
        public static EconomyConfig Load(string json)
        {
            var errors = new List<string>();

            EconomyFileDto file = null;
            try
            {
                file = JsonConvert.DeserializeObject<EconomyFileDto>(json ?? "");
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

            var basePrices = ReadTable<Good>(file.BasePrices, "basePrices", 1, errors);
            var output = ReadTable<ResourceType>(file.OutputPer1000Workers, "outputPer1000Workers", 1, errors);
            var taxLevels = ReadTable<TaxLevel>(file.TaxLevelPerMille, "taxLevelPerMille", 0, errors);
            var classes = ReadClasses(file.Classes, errors);
            var jobs = ReadNumber(file.JobsPerStationLevel, "jobsPerStationLevel", 1, errors);
            var productionTax = ReadNumber(file.ProductionTaxPerMille, "productionTaxPerMille", 0, errors);
            if (productionTax > 1000)
                errors.Add($"productionTaxPerMille: {productionTax} is more than 1000 (100%).");
            var salary = ReadNumber(file.SalaryPerProvince, "salaryPerProvince", 0, errors);
            var upkeep = ReadNumber(file.UpkeepPerStationLevel, "upkeepPerStationLevel", 0, errors);
            var courtAndArmy = ReadNumber(file.CourtAndArmy, "courtAndArmy", 0, errors);

            var upgrade = file.StationUpgrade ?? new StationUpgradeDto(); // so that every number is reported missing
            var upgradeGold = ReadNumber(upgrade.GoldPerLevel, "stationUpgrade.goldPerLevel", 0, errors);
            var upgradeWood = ReadNumber(upgrade.WoodPerLevel, "stationUpgrade.woodPerLevel", 0, errors);
            var upgradeStone = ReadNumber(upgrade.StonePerLevel, "stationUpgrade.stonePerLevel", 0, errors);
            var upgradeDays = ReadNumber(upgrade.Days, "stationUpgrade.days", 1, errors);

            var localPrices = ReadLocalPrices(file.LocalPricePerMille, errors);

            if (errors.Count > 0)
                throw new DataValidationException(FileName, errors);

            return new EconomyConfig(basePrices, output, jobs, classes, productionTax, taxLevels,
                salary, upkeep, courtAndArmy,
                new StationUpgradeConfig(upgradeGold, upgradeWood, upgradeStone, upgradeDays), localPrices);
        }

        private static Dictionary<SocialClass, SocialClassConfig> ReadClasses(
            Dictionary<string, SocialClassDto> source, List<string> errors)
        {
            var result = new Dictionary<SocialClass, SocialClassConfig>();
            var errorsBefore = errors.Count;

            foreach (var (socialClass, dto) in ReadKeys<SocialClass, SocialClassDto>(source, "classes", errors))
            {
                var where = "classes." + socialClass;
                if (dto == null)
                {
                    errors.Add($"{where}: missing.");
                    continue;
                }

                var share = ReadNumber(dto.SharePerMille, where + ".sharePerMille", 0, errors);
                var food = ReadNumber(dto.Food, where + ".food", 0, errors);
                var wood = ReadNumber(dto.Wood, where + ".wood", 0, errors);
                var stone = ReadNumber(dto.Stone, where + ".stone", 0, errors);
                var headTax = ReadNumber(dto.HeadTax, where + ".headTax", 0, errors);
                if (errors.Count == errorsBefore)
                    result.Add(socialClass, new SocialClassConfig(share, food, wood, stone, headTax));
            }

            // Only when all classes were read; otherwise the sum is wrong because of the other errors.
            if (errors.Count == errorsBefore)
            {
                var sum = result.Values.Sum(c => (long)c.SharePerMille);
                if (sum != 1000)
                    errors.Add($"classes: the shares add up to {sum}, not 1000.");
            }
            return result;
        }

        /// <summary>Reads the prices by distance. Farther from the producer must never be cheaper.</summary>
        private static List<int> ReadLocalPrices(List<int?> source, List<string> errors)
        {
            const string where = "localPricePerMille";
            if (source == null || source.Count == 0)
            {
                errors.Add($"{where}: missing.");
                return new List<int>();
            }

            var result = source.Select((value, i) => ReadNumber(value, $"{where}[{i}]", 1, errors)).ToList();
            for (var i = 1; i < result.Count; i++)
            {
                if (result[i] < result[i - 1])
                    errors.Add($"{where}[{i}]: {result[i]} is less than the number before it.");
            }
            return result;
        }

        /// <summary>Reads a table with one number for every value of the enum.</summary>
        private static Dictionary<TKey, int> ReadTable<TKey>(Dictionary<string, int?> source, string where,
            int min, List<string> errors) where TKey : struct, Enum
        {
            var result = new Dictionary<TKey, int>();
            foreach (var (key, value) in ReadKeys<TKey, int?>(source, where, errors))
                result.Add(key, ReadNumber(value, $"{where}.{key}", min, errors));
            return result;
        }

        /// <summary>
        /// Returns every value of the enum with what the file has for it, or null if it has nothing.
        /// Reports the names in the file that are not in the enum, e.g. a typing mistake.
        /// </summary>
        private static List<(TKey Key, TValue Value)> ReadKeys<TKey, TValue>(Dictionary<string, TValue> source,
            string where, List<string> errors) where TKey : struct, Enum
        {
            var table = source ?? new Dictionary<string, TValue>();
            var names = Enum.GetNames(typeof(TKey));
            foreach (var unknown in table.Keys.Except(names))
                errors.Add($"{where}: unknown name '{unknown}'.");

            var result = new List<(TKey, TValue)>();
            foreach (var name in names)
            {
                table.TryGetValue(name, out var value);
                result.Add(((TKey)Enum.Parse(typeof(TKey), name), value));
            }
            return result;
        }

        private static int ReadNumber(int? value, string where, int min, List<string> errors)
        {
            if (value == null)
                errors.Add($"{where}: missing.");
            else if (value < min)
                errors.Add($"{where}: {value} is less than {min}.");
            return value ?? 0;
        }
    }
}
