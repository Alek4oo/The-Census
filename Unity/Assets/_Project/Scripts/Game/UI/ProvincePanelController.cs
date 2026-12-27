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
    /// Shows the selected province in ProvincePanel.uxml and lets the player change its tax and upgrade
    /// its station. Listens to MapView.ProvinceSelected; the map does not know about the panel.
    /// It reads only the KnowledgeBase and changes the game only with commands.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ProvincePanelController : MonoBehaviour
    {
        private const string ActiveClass = "province-panel__button--active";

        [SerializeField] private MapView mapView;
        [SerializeField] private GameBootstrap bootstrap;

        private GameSimulation _simulation;
        private Province _province;
        private VisualElement _panel;
        private VisualElement _orders;
        private Label _name;
        private Label _capital;
        private Label _resource;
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
                || _taxNormal == null || _taxHigh == null || _upgrade == null)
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
            if (date.Day == 1)
                ShowPrices(); // new prices come with the monthly report
            ShowOrders(); // the upgrade can finish on any day
        }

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
            // InvariantCulture: English month names and number format on every computer.
            if (orders.UpgradeDoneDate != null)
                return "Ready on " + orders.UpgradeDoneDate.Value.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            if (orders.UpgradeCost == null)
                return "Highest level";

            var cost = orders.UpgradeCost.Value.ToString("N0", CultureInfo.InvariantCulture);
            return $"Upgrade station ({cost} gold)";
        }

        private void ShowError(string error)
        {
            _error.text = error ?? "";
            _error.style.display = string.IsNullOrEmpty(error) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
