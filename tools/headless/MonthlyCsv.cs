using System;
using System.IO;
using System.Linq;
using Census.Core.Simulation;

namespace Census.Headless
{
    /// <summary>
    /// Writes one line for each month of the game to a CSV file, for tools/balance/balance.py or a spreadsheet.
    /// Amounts are in units and prices in gold. The numbers always use a dot, whatever the language of the computer.
    /// </summary>
    internal sealed class MonthlyCsv : IDisposable
    {
        private readonly StreamWriter _writer;

        /// <summary>Creates the file, or replaces it, and writes the names of the columns.</summary>
        public MonthlyCsv(string path, World world)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(folder); // does nothing if it is already there
            _writer = new StreamWriter(path);

            var goods = world.Market.Goods.Select(g => g.Good.ToString().ToLowerInvariant())
                .SelectMany(g => new[] { g + "_output", g + "_need", g + "_price" });
            _writer.WriteLine("date,population," + string.Join(",", goods) + ",income,expenses,treasury");
        }

        /// <summary>Adds the month that has just been calculated. Call it on the 1st, after the day is over.</summary>
        public void WriteMonth(World world)
        {
            // Inside, amounts are in 1/1000 and prices in 1/100. decimal, so that 0.99 is exactly 0.99.
            var goods = world.Market.Goods.SelectMany(g => new[] { g.Supply / 1000m, g.Need / 1000m, g.Price / 100m });

            _writer.WriteLine(string.Join(",", new[]
                {
                    FormattableString.Invariant($"{world.Clock.Date:yyyy-MM-dd}"),
                    FormattableString.Invariant($"{world.Provinces.Sum(p => (long)p.Population)}")
                }
                .Concat(goods.Select(number => FormattableString.Invariant($"{number}")))
                .Concat(new[]
                {
                    world.Countries.Sum(c => c.LastBudget.Income),
                    world.Countries.Sum(c => c.LastBudget.Expenses),
                    world.Countries.Sum(c => c.Treasury)
                }.Select(gold => FormattableString.Invariant($"{gold}")))));
        }

        public void Dispose() => _writer.Dispose();
    }
}
