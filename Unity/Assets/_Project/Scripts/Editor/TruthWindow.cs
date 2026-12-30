using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Census.Core.Simulation;
using Census.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Editor
{
    /// <summary>
    /// Menu Census → Truth: a table with the real values of every province next to those that the player has been
    /// told. For testing and for showing how the game works. It is in Census.Editor, so it is never in the build,
    /// and it is the only window that may read the real values.
    /// </summary>
    public sealed class TruthWindow : EditorWindow
    {
        private const string NotPlaying = "Press Play to see the truth.";

        private GameBootstrap _bootstrap;
        private World _world;
        private int _shownDay;
        private Label _summary;
        private MultiColumnListView _table;

        [MenuItem("Census/Truth")]
        public static void Open()
        {
            var window = GetWindow<TruthWindow>("Truth");
            window.minSize = new Vector2(500, 200);
        }

        private void CreateGUI()
        {
            _world = null; // the table is new, so it must be filled again

            _summary = new Label(NotPlaying);
            _summary.style.marginTop = 4;
            _summary.style.marginBottom = 4;
            _summary.style.marginLeft = 4;
            rootVisualElement.Add(_summary);

            _table = new MultiColumnListView
            {
                sortingMode = ColumnSortingMode.Default, // a click on a header sorts by it
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly,
                fixedItemHeight = 20
            };
            _table.style.flexGrow = 1;
            rootVisualElement.Add(_table);

            _table.columns.Add(new Column
            {
                name = "province",
                title = "Province",
                width = 150,
                makeCell = () => new Label(),
                bindCell = (cell, i) => ((Label)cell).text = NameOf(_world.Provinces[i]),
                comparison = (a, b) =>
                    string.CompareOrdinal(NameOf(_world.Provinces[a]), NameOf(_world.Provinces[b]))
            });
            AddNumbers("People", p => p.Population);
            AddNumbers("Reported people", p => ReportOf(p)?.Declaration.Population);
            // Output and gold are counted in 1/1000.
            AddNumbers("Output", p => p.Station.LastOutput / 1000);
            AddNumbers("Reported output", p => ReportOf(p)?.Declaration.Output / 1000);
            AddNumbers("Honesty", p => p.Governor.Honesty);
            AddNumbers("Loyalty", p => p.Governor.Loyalty);
            AddNumbers("Stolen gold", p => p.Governor.StolenGold / 1000);
        }

        /// <summary>Unity calls it about 10 times a second, also during Play.</summary>
        private void OnInspectorUpdate()
        {
            if (_table == null)
                return; // CreateGUI has not run yet

            var world = FindWorld();
            if (world == _world && (world == null || world.Clock.DayNumber == _shownDay))
                return;

            var isNewGame = world != _world;
            _world = world;
            _shownDay = world?.Clock.DayNumber ?? 0;
            _summary.text = world == null ? NotPlaying : Summary(world);
            if (isNewGame)
            {
                _table.itemsSource = world?.Provinces.ToList() ?? new List<ProvinceState>();
                _table.Rebuild();
            }
            else
            {
                _table.RefreshItems();
            }
        }

        private World FindWorld()
        {
            if (!Application.isPlaying)
                return null;
            if (_bootstrap == null) // also after Play was stopped and started again
                _bootstrap = FindAnyObjectByType<GameBootstrap>();
            return _bootstrap == null ? null : _bootstrap.Simulation?.World;
        }

        private static string Summary(World world)
        {
            var real = world.Provinces.Sum(p => (long)p.Population);
            var reported = world.Provinces.Sum(p =>
                (long)(world.Knowledge.GetReport(p.ProvinceId)?.Declaration.Population ?? 0));
            var stolen = world.Provinces.Sum(p => p.Governor.StolenGold) / 1000;
            var date = world.Clock.Date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            return $"{date}: {Format(real)} people, {Format(reported)} reported, {Format(stolen)} gold stolen";
        }

        /// <summary>One column with a number for each province, or "-" where there is none.</summary>
        private void AddNumbers(string title, Func<ProvinceState, long?> number)
        {
            _table.columns.Add(new Column
            {
                name = title,
                title = title,
                width = 110,
                makeCell = () =>
                {
                    var label = new Label();
                    label.style.unityTextAlign = TextAnchor.MiddleRight;
                    label.style.paddingRight = 8;
                    return label;
                },
                bindCell = (cell, i) =>
                {
                    var value = number(_world.Provinces[i]);
                    ((Label)cell).text = value == null ? "-" : Format(value.Value);
                },
                comparison = (a, b) => Nullable.Compare(number(_world.Provinces[a]), number(_world.Provinces[b]))
            });
        }

        private string NameOf(ProvinceState province) => _world.Map.GetById(province.ProvinceId).Name;

        /// <summary>The last report that has reached the capital, so it is a little old.</summary>
        private ProvinceReport ReportOf(ProvinceState province) => _world.Knowledge.GetReport(province.ProvinceId);

        private static string Format(long number) => number.ToString("N0", CultureInfo.InvariantCulture);
    }
}
