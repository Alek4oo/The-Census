using System;
using System.Globalization;
using Census.Core.Model;
using Census.Core.Simulation;
using Census.Game.Map;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Game.UI
{
    /// <summary>
    /// Shows the selected province in ProvincePanel.uxml, with its governor and his last report, and lets the
    /// player change its tax and upgrade its station. Listens to MapView.ProvinceSelected; the map does not know
    /// about the panel. It reads only the KnowledgeBase and changes the game only with commands.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ProvincePanelController : MonoBehaviour
    {
        private const string ActiveClass = "province-panel__button--active";

        [SerializeField] private MapView mapView;
        [SerializeField] private GameBootstrap bootstrap;

        private GameSimulation _simulation;
        private Province _province;
        private ProvinceReport _shownReport;
        private VisualElement _panel;
        private VisualElement _orders;
        private Label _name;
        private Label _capital;
        private Label _resource;
        private VisualElement _report;
        private Label _reportDate;
        private Label _population;
        private Label _output;
        private Label _taxSent;
        private VisualElement _governor;
        private Label _governorName;
        private ProgressBar _loyalty;
        private Label _inOffice;
        private Label _prices;
        private Label _station;
        private Label _error;
        private Button _close;
        private Button _taxLow;
        private Button _taxNormal;
        private Button _taxHigh;
        private Button _upgrade;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _panel = root.Q<VisualElement>("province-panel");
            _orders = root.Q<VisualElement>("orders");
            _name = root.Q<Label>("name");
            _capital = root.Q<Label>("capital");
            _resource = root.Q<Label>("resource");
            _report = root.Q<VisualElement>("report");
            _reportDate = root.Q<Label>("report-date");
            _population = root.Q<Label>("population");
            _output = root.Q<Label>("output");
            _taxSent = root.Q<Label>("tax-sent");
            _governor = root.Q<VisualElement>("governor");
            _governorName = root.Q<Label>("governor-name");
            _loyalty = root.Q<ProgressBar>("loyalty");
            _inOffice = root.Q<Label>("in-office");
            _prices = root.Q<Label>("prices");
            _station = root.Q<Label>("station");
            _error = root.Q<Label>("error");
            _close = root.Q<Button>("close");
            _taxLow = root.Q<Button>("tax-low");
            _taxNormal = root.Q<Button>("tax-normal");
            _taxHigh = root.Q<Button>("tax-high");
            _upgrade = root.Q<Button>("upgrade");

            if (_panel == null || _orders == null || _name == null || _capital == null || _resource == null
                || _prices == null || _station == null || _error == null || _close == null || _taxLow == null
                || _taxNormal == null || _taxHigh == null || _upgrade == null || _report == null
                || _reportDate == null || _population == null || _output == null || _taxSent == null
                || _governor == null || _governorName == null || _loyalty == null || _inOffice == null)
            {
                Debug.LogError("ProvincePanelController: ProvincePanel.uxml is missing an element.");
                enabled = false;
                return;
            }

            Hide();

            if (mapView == null)
                mapView = FindAnyObjectByType<MapView>();
            if (bootstrap == null)
                bootstrap = FindAnyObjectByType<GameBootstrap>();
            if (mapView == null || bootstrap == null || bootstrap.Simulation == null)
            {
                Debug.LogError("ProvincePanelController: there is no map or no simulation.");
                enabled = false;
                return;
            }

            _simulation = bootstrap.Simulation;
            _simulation.DayAdvanced += OnDayAdvanced;
            _simulation.Commands.CommandExecuted += ShowOrders;
            mapView.ProvinceSelected += Show;
            _close.RegisterCallback<PointerDownEvent>(OnClosePressed, TrickleDown.TrickleDown);
            _taxLow.clicked += SetLowTax;
            _taxNormal.clicked += SetNormalTax;
            _taxHigh.clicked += SetHighTax;
            _upgrade.clicked += Upgrade;
        }

        private void OnDisable()
        {
            if (_simulation == null)
                return; // OnEnable stopped before subscribing

            _simulation.DayAdvanced -= OnDayAdvanced;
            _simulation.Commands.CommandExecuted -= ShowOrders;
            mapView.ProvinceSelected -= Show;
            _close.UnregisterCallback<PointerDownEvent>(OnClosePressed, TrickleDown.TrickleDown);
            _taxLow.clicked -= SetLowTax;
            _taxNormal.clicked -= SetNormalTax;
            _taxHigh.clicked -= SetHighTax;
            _upgrade.clicked -= Upgrade;
            _simulation = null;
        }

        private void SetLowTax() => SetTax(TaxLevel.Low);
        private void SetNormalTax() => SetTax(TaxLevel.Normal);
        private void SetHighTax() => SetTax(TaxLevel.High);

        private void SetTax(TaxLevel level)
        {
            Submit(new SetTaxLevelCommand(WorldFactory.OttomanEmpireId, _province.Id, level));
        }

        private void Upgrade()
        {
            Submit(new UpgradeStationCommand(WorldFactory.OttomanEmpireId, _province.Id));
        }

        /// <summary>Gives the order. If it is refused, the panel says why.</summary>
        private void Submit(ICommand command)
        {
            var result = _simulation.Commands.Submit(command);
            ShowError(result.Error);
        }

        /// <summary>
        /// Closes on press, not on release like a normal click: a button that has just appeared under a mouse
        /// that does not move can miss the release. The panel disappears a moment later, so that the map does not
        /// take the same press as a click on the province under the panel.
        /// </summary>
        private void OnClosePressed(PointerDownEvent press)
        {
            if (press.button == 0)
                _panel.schedule.Execute(Hide);
        }

        private void Show(Province province)
        {
            if (province == null)
            {
                Hide();
                return;
            }

            _province = province;
            _name.text = province.Name;
            _resource.text = $"Resource: {province.Resource}";
            _capital.style.display = province.IsCapital ? DisplayStyle.Flex : DisplayStyle.None;
            ShowError(null);
            ShowReport(_simulation.World.Knowledge.GetReport(province.Id));
            ShowGovernor();
            ShowPrices();
            ShowOrders();
            _panel.style.display = DisplayStyle.Flex;
        }

        private void Hide()
        {
            _province = null;
            _panel.style.display = DisplayStyle.None;
        }

        private void OnDayAdvanced(DateTime date)
        {
            if (_province == null)
                return;

            // Couriers come on many days of the month, not only on the 1st.
            var report = _simulation.World.Knowledge.GetReport(_province.Id);
            if (report != _shownReport)
                ShowReport(report);
            if (date.Day == 1)
                ShowPrices(); // new prices come with the monthly report
            ShowGovernor();
            ShowOrders(); // the upgrade can finish on any day
        }

        /// <summary>
        /// What the governor wrote last. The date is that of the letter and not of today, so the player sees how
        /// old the numbers are. Nothing here may hint that they can be false.
        /// </summary>
        private void ShowReport(ProvinceReport report)
        {
            _shownReport = report;
            _report.style.display = report == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (report == null)
                return;

            var declaration = report.Declaration;
            _reportDate.text = "Report of " + Format(report.WrittenOn, "d MMMM yyyy");
            _population.text = "Population: " + Format(declaration.Population);
            // The report counts in 1/1000 of a unit and of gold.
            _output.text = $"Output: {Format(declaration.Output / 1000)} {_province.Resource}";
            _taxSent.text = $"Tax sent: {Format(report.TaxSent / 1000)} gold";
        }

        /// <summary>Who rules the province, or nothing if it is not the player's.</summary>
        private void ShowGovernor()
        {
            var governor = _simulation.World.Knowledge.GetGovernor(_province.Id);
            _governor.style.display = governor == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (governor == null)
                return;

            _governorName.text = "Governor: " + governor.Name;
            _loyalty.value = governor.Loyalty;
            _loyalty.title = Format(governor.Loyalty);
            _inOffice.text = "In office since " + Format(governor.AppointedOn, "MMMM yyyy");
        }

        // InvariantCulture: English month names and number format on every computer.
        private static string Format(DateTime date, string format)
        {
            return date.ToString(format, CultureInfo.InvariantCulture);
        }

        private static string Format(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>What people pay here. Cheaper near the producers, more expensive far from them.</summary>
        private void ShowPrices()
        {
            if (_province == null)
                return;

            var text = "Local prices:";
            foreach (Good good in Enum.GetValues(typeof(Good)))
            {
                var price = _simulation.World.Knowledge.GetLocalPrice(_province.Id, good);
                if (price == null)
                {
                    text = "Local prices: no reports yet";
                    break;
                }
                text += $"\n   {good}  " + (price.Value / 100m).ToString("0.00", CultureInfo.InvariantCulture);
            }
            _prices.text = text;
        }

        /// <summary>Shows the current tax and station, or nothing if the province is not the player's.</summary>
        private void ShowOrders()
        {
            if (_province == null)
                return;

            var orders = _simulation.World.Knowledge.GetOrders(_province.Id);
            _orders.style.display = orders == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (orders == null)
                return;

            _taxLow.EnableInClassList(ActiveClass, orders.TaxLevel == TaxLevel.Low);
            _taxNormal.EnableInClassList(ActiveClass, orders.TaxLevel == TaxLevel.Normal);
            _taxHigh.EnableInClassList(ActiveClass, orders.TaxLevel == TaxLevel.High);

            _station.text = $"Station level: {orders.StationLevel} / {Province.MaxStationLevel}";
            _upgrade.text = UpgradeText(orders);
            _upgrade.SetEnabled(orders.UpgradeDoneDate == null && orders.UpgradeCost != null);
        }

        private static string UpgradeText(ProvinceOrders orders)
        {
            if (orders.UpgradeDoneDate != null)
                return "Ready on " + Format(orders.UpgradeDoneDate.Value, "d MMMM yyyy");
            if (orders.UpgradeCost == null)
                return "Highest level";

            return $"Upgrade station ({Format(orders.UpgradeCost.Value)} gold)";
        }

        private void ShowError(string error)
        {
            _error.text = error ?? "";
            _error.style.display = string.IsNullOrEmpty(error) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
