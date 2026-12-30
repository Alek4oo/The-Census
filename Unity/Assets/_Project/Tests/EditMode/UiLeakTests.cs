using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Census.Core.Tests
{
    /// <summary>
    /// The rule of the game: the UI shows only what the player knows (KnowledgeBase), never the real values.
    /// The compiler cannot check it, so this test reads the code of the UI as text.
    /// </summary>
    public class UiLeakTests
    {
        // Everything through which the UI could reach the truth. Also "world.Market" with a local variable.
        private static readonly Regex Forbidden = new Regex(
            @"\b(ProvinceState|TryGetProvince|Honesty|StolenGold|LastDeclaration|LastOutput"
            + @"|HiddenPopulationPerMille|HiddenOutputPerMille)\b|\bworld\s*\.\s*(Provinces|Market)\b",
            RegexOptions.IgnoreCase);

        private static List<string> FindLeaks(string code)
        {
            return Forbidden.Matches(code).Cast<Match>().Select(m => m.Value).ToList();
        }

        [Test]
        public void UiCode_NeverReadsTheRealValues()
        {
            var folder = Path.Combine(Application.dataPath, "_Project", "Scripts", "Game", "UI");
            var files = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
            Assert.That(files, Is.Not.Empty, "The UI code has moved. Change the folder in this test.");

            var leaks = files.SelectMany(f => FindLeaks(File.ReadAllText(f))
                .Select(leak => $"{Path.GetFileName(f)}: {leak}"));

            Assert.That(leaks, Is.Empty, "The UI may read only World.Knowledge.");
        }

        /// <summary>A test that has never failed proves nothing, so here it must find something.</summary>
        [TestCase("_simulation.World.Market[Good.Food].Price")]
        [TestCase("_simulation.World.Provinces[0].Population")]
        [TestCase("var world = _simulation.World; Show(world.Market);")]
        [TestCase("_simulation.World\n    .Provinces.Sum(p => p.Population)")]
        [TestCase("world.TryGetProvince(4, out var province)")]
        [TestCase("private ProvinceState _state;")]
        [TestCase("governor.Honesty.ToString()")]
        public void FindLeaks_CodeThatReadsTheTruth_IsFound(string code)
        {
            Assert.That(FindLeaks(code), Is.Not.Empty);
        }

        [TestCase("_simulation.World.Knowledge.GetReport(_province.Id)")]
        [TestCase("_simulation.World.Knowledge.GetGovernor(4).Loyalty")]
        [TestCase("bootstrap.Provinces.GetById(4).Name")] // only the fixed facts of the map
        public void FindLeaks_CodeThatReadsTheKnowledge_IsAllowed(string code)
        {
            Assert.That(FindLeaks(code), Is.Empty);
        }
    }
}
