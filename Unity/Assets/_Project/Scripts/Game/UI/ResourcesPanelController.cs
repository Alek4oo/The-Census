using System;
using System.Globalization;
using Census.Core.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Game.UI
{
    /// <summary>
    /// The table with the output, need and price of every good and with the gold of the state
    /// (ResourcesPanel.uxml). Shows only the monthly report from the KnowledgeBase, never the real values.
    /// The Resources button in the top bar opens and closes it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ResourcesPanelController : MonoBehaviour
    {
        private const string RowClass = "resources-panel__row";
        private const string CellClass = "resources-panel__cell";

        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private TopBarController topBar;

        private GameSimulation _simulation;
        private EconomyReport _shown;
        private VisualElement _panel;
        private VisualElement _table;
        private VisualElement _rows;
        private Label _reportDate;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _panel = root.Q<VisualElement>("resources-panel");
            _table = root.Q<VisualElement>("table");
            _rows = root.Q<VisualElement>("rows");
            _reportDate = root.Q<Label>("report-date");

            if (_panel == null || _table == null || _rows == null || _reportDate == null)
            {
                Debug.LogError("ResourcesPanelController: ResourcesPanel.uxml is missing an element.");
                enabled = false;
                return;
            }

            _panel.style.display = DisplayStyle.None;

            if (bootstrap == null)
                bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (topBar == null)
                topBar = FindAnyObjectByType<TopBarController>();
            if (bootstrap == null || bootstrap.Simulation == null || topBar == null)
            {
                Debug.LogError("ResourcesPanelController: there is no simulation or no top bar.");
                enabled = false;
                return;
            }

            _simulation = bootstrap.Simulation;
            _simulation.DayAdvanced += OnDayAdvanced;
            topBar.ResourcesClicked += Toggle;
            Show(_simulation.World.Knowledge.LatestEconomy);
        }

        private void OnDisable()
        {
            if (_simulation == null)
                return; // OnEnable stopped before subscribing

            _simulation.DayAdvanced -= OnDayAdvanced;
            topBar.ResourcesClicked -= Toggle;
            _simulation = null;
        }

        private void Toggle()
        {
            var isOpen = _panel.style.display == DisplayStyle.Flex;
            _panel.style.display = isOpen ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void OnDayAdvanced(DateTime date)
        {
            // The day changes many times a second, but a new report comes only once a month.
            var latest = _simulation.World.Knowledge.LatestEconomy;
            if (latest != _shown)
                Show(latest);
        }

        /// <summary>Fills the table again. Without a report there is only the text "No reports yet".</summary>
        private void Show(EconomyReport report)
        {
            _shown = report;
            _rows.Clear();
            _table.style.display = report == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (report == null)
            {
                _reportDate.text = "No reports yet";
                return;
            }

            // InvariantCulture: English month names and number format on every computer.
            _reportDate.text = "Report of " + report.Date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            foreach (var good in report.Goods)
            {
                AddRow(good.Good.ToString(), good.Output, good.Need, good.Balance,
                    (good.Price / 100m).ToString("0.00", CultureInfo.InvariantCulture),
                    good.Price > good.PreviousPrice ? "▲" : good.Price < good.PreviousPrice ? "▼" : "");
            }

            var budget = report.Budget;
            AddRow("Gold", budget.Income, budget.Expenses, budget.Balance, "", ""); // gold is the money: no price
        }

        private void AddRow(string resource, long output, long need, long balance, string price, string trend)
        {
            var row = new VisualElement();
            row.AddToClassList(RowClass);

            AddCell(row, resource).AddToClassList(CellClass + "--name");
            AddCell(row, output.ToString("N0", CultureInfo.InvariantCulture));
            AddCell(row, need.ToString("N0", CultureInfo.InvariantCulture));
            AddCell(row, balance.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture))
                .EnableInClassList(CellClass + "--negative", balance < 0);
            AddCell(row, price);
            AddCell(row, trend).AddToClassList(CellClass + "--trend");

            _rows.Add(row);
        }

        private static Label AddCell(VisualElement row, string text)
        {
            var cell = new Label(text);
            cell.AddToClassList(CellClass);
            row.Add(cell);
            return cell;
        }
    }
}
