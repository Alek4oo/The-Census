using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Simulation;

namespace Census.Headless
{
    /// <summary>
    /// Plays the game without Unity and without a player, as fast as the computer can.
    /// Run it from the root folder of the repository; all arguments are optional:
    ///   dotnet run --project tools/headless -- [years] [seed] [path to the data folder] [--csv file]
    /// With --csv it also writes one line for each month, for tools/balance/balance.py.
    /// Exit code: 0 = success, 1 = the simulation or the data failed, 2 = wrong arguments.
    /// </summary>
    internal static class Program
    {
        private const int DefaultYears = 40; // 1768-1808, one full campaign
        private const int MaxYears = 1000;
        private const ulong DefaultSeed = 42;
        private const string DefaultPath = "Unity/Assets/StreamingAssets/Data";

        private static int Main(string[] args)
        {
            string csvPath = null;
            var csvIndex = Array.IndexOf(args, "--csv");
            if (csvIndex >= 0 && csvIndex + 1 < args.Length)
            {
                csvPath = args[csvIndex + 1];
                // The other arguments are found by their place, so take these two out.
                args = args.Where((_, i) => i != csvIndex && i != csvIndex + 1).ToArray();
            }

            var years = DefaultYears;
            var seed = DefaultSeed;
            if (args.Length > 3 || args.Contains("--csv") // --csv without a file, or twice
                || (args.Length > 0 && !int.TryParse(args[0], out years))
                || (args.Length > 1 && !ulong.TryParse(args[1], out seed))
                || years < 1 || years > MaxYears)
            {
                Console.Error.WriteLine("Usage: dotnet run --project tools/headless -- [years 1-"
                    + MaxYears + "] [seed] [path to the data folder] [--csv file]");
                return 2;
            }

            try
            {
                Run(years, seed, args.Length > 2 ? args[2] : DefaultPath, csvPath);
                return 0;
            }
            catch (Exception e)
            {
                // The top level of a tool: whatever went wrong, print it and report failure.
                Console.Error.WriteLine("FAILED: " + e);
                return 1;
            }
        }

        private static void Run(int years, ulong seed, string path, string csvPath)
        {
            var map = ProvinceLoader.Load(File.ReadAllText(Path.Combine(path, "provinces.json")));
            var economy = EconomyLoader.Load(File.ReadAllText(Path.Combine(path, "economy.json")));
            var governors = GovernorLoader.Load(File.ReadAllText(Path.Combine(path, "governors.json")), map.Count);
            var simulation = GameSimulation.CreateNew(map, economy, governors, seed);
            var world = simulation.World;
            var end = world.Clock.Date.AddYears(years);

            Console.WriteLine($"{map.Count} provinces, {years} years, seed {seed}");
            PrintState(world);

            using var csv = csvPath == null ? null : new MonthlyCsv(csvPath, world);
            var stopwatch = Stopwatch.StartNew();
            while (world.Clock.Date < end)
            {
                simulation.AdvanceDay();
                if (world.Clock.IsMonthStart)
                    csv?.WriteMonth(world);
                if (world.Clock.IsYearStart && world.Clock.Date.Year % 10 == 0 || world.Clock.Date == end)
                    PrintState(world);
            }

            Console.WriteLine($"Done: {world.Clock.DayNumber} days in {stopwatch.ElapsedMilliseconds} ms");
            Console.WriteLine($"Hash: {StateHasher.Hash(world):X16}");
        }

        private static void PrintState(World world)
        {
            var date = world.Clock.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var population = world.Provinces.Sum(p => (long)p.Population);
            var treasury = world.Countries.Sum(c => c.Treasury);
            Console.WriteLine($"{date}  population {population}  treasury {treasury}");
        }
    }
}
