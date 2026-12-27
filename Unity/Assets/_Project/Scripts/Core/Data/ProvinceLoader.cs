using System;
using System.Collections.Generic;
using System.Linq;
using Census.Core.Model;
using Newtonsoft.Json;

namespace Census.Core.Data
{
    /// <summary>
    /// Reads provinces.json text into a ProvinceRegistry and checks that the data makes sense.
    /// Takes the text, not a file path, so it can be tested without a disk or Unity.
    /// </summary>
    public static class ProvinceLoader
    {
        private const string FileName = "provinces.json";

        /// <summary>Parses and checks the JSON. Throws DataValidationException listing all problems.</summary>
        public static ProvinceRegistry Load(string json)
        {
            var errors = new List<string>();

            ProvinceFileDto file = null;
            try
            {
                file = JsonConvert.DeserializeObject<ProvinceFileDto>(json ?? "");
            }
            catch (JsonException e)
            {
                errors.Add("Invalid JSON: " + e.Message);
            }

            if (file?.Provinces == null || file.Provinces.Count == 0)
            {
                if (errors.Count == 0)
                    errors.Add("No provinces in the file.");
                throw new DataValidationException(FileName, errors);
            }

            var provinces = new List<Province>();
            foreach (var dto in file.Provinces)
            {
                var province = ToProvince(dto, errors);
                if (province != null)
                    provinces.Add(province);
            }

            CheckUnique(provinces, p => p.Id, "id", id => id.ToString(), errors);
            CheckUnique(provinces, p => p.ColorKey, "colour", c => "#" + c.ToString("X6"), errors);
            CheckUnique(provinces, p => p.Key, "key", k => k, errors);
            CheckNeighbors(provinces, errors);

            var capitals = provinces.Count(p => p.IsCapital);
            if (capitals != 1)
                errors.Add($"There must be exactly one capital, found {capitals}.");

            if (errors.Count > 0)
                throw new DataValidationException(FileName, errors);

            return new ProvinceRegistry(provinces);
        }

        private static Province ToProvince(ProvinceDto dto, List<string> errors)
        {
            var where = $"Province {dto.Id} ({dto.Key ?? "no key"})";
            var ok = true;

            if (!ColorParser.TryParse(dto.Color, out var color))
            {
                errors.Add($"{where}: colour '{dto.Color}' is not #RRGGBB.");
                ok = false;
            }
            else if (MapColors.IsReserved(color))
            {
                errors.Add($"{where}: colour {dto.Color} is reserved for sea or foreign land.");
                ok = false;
            }

            // Enum.TryParse would also accept numbers like "3", so check the name exactly.
            if (dto.Resource == null || !Enum.IsDefined(typeof(ResourceType), dto.Resource))
            {
                errors.Add($"{where}: unknown resource '{dto.Resource}'.");
                ok = false;
            }

            if (dto.Population == null)
            {
                errors.Add($"{where}: population is missing.");
                ok = false;
            }

            if (dto.StationLevel == null)
            {
                errors.Add($"{where}: stationLevel is missing.");
                ok = false;
            }

            if (!ok)
                return null;

            try
            {
                var resource = (ResourceType)Enum.Parse(typeof(ResourceType), dto.Resource);
                return new Province(dto.Id, dto.Key, dto.Name, color, resource, dto.IsCapital,
                    dto.Neighbors ?? new List<int>(), dto.Population.Value, dto.StationLevel.Value);
            }
            catch (ArgumentException e)
            {
                errors.Add($"{where}: {e.Message}");
                return null;
            }
        }

        private static void CheckUnique<T>(List<Province> provinces, Func<Province, T> value, string what,
            Func<T, string> show, List<string> errors)
        {
            foreach (var group in provinces.GroupBy(value).Where(g => g.Count() > 1))
                errors.Add($"Duplicate {what} {show(group.Key)} in provinces {string.Join(", ", group.Select(p => p.Id))}.");
        }

        private static void CheckNeighbors(List<Province> provinces, List<string> errors)
        {
            var byId = provinces.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (var p in provinces)
            {
                foreach (var n in p.NeighborIds)
                {
                    if (!byId.TryGetValue(n, out var other))
                        errors.Add($"Province {p.Id}: neighbour {n} does not exist.");
                    else if (!other.NeighborIds.Contains(p.Id))
                        errors.Add($"Province {p.Id} lists {n} as a neighbour, but {n} does not list {p.Id}.");
                }
            }
        }
    }
}
