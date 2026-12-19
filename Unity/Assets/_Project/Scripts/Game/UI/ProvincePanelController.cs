using Census.Core.Model;
using Census.Game.Map;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Game.UI
{
    /// <summary>
    /// Shows the selected province in ProvincePanel.uxml. Listens to MapView.ProvinceSelected;
    /// the map does not know about the panel. For now it shows only the static map data
    /// (name, resource, capital); simulated values will come from the KnowledgeBase later.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ProvincePanelController : MonoBehaviour
    {
        [SerializeField] private MapView mapView;

        private VisualElement _panel;
        private Label _name;
        private Label _capital;
        private Label _resource;
        private Button _close;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _panel = root.Q<VisualElement>("province-panel");
            _name = root.Q<Label>("name");
            _capital = root.Q<Label>("capital");
            _resource = root.Q<Label>("resource");
            _close = root.Q<Button>("close");

            if (_panel == null || _name == null || _capital == null || _resource == null || _close == null)
            {
                Debug.LogError("ProvincePanelController: ProvincePanel.uxml is missing an element.");
                enabled = false;
                return;
            }

            if (mapView == null)
                mapView = FindFirstObjectByType<MapView>();
            if (mapView != null)
                mapView.ProvinceSelected += Show;

            _close.clicked += Hide;
            Hide();
        }

        private void OnDisable()
        {
            if (mapView != null)
                mapView.ProvinceSelected -= Show;
            if (_close != null)
                _close.clicked -= Hide;
        }

        private void Show(Province province)
        {
            if (province == null)
            {
                Hide();
                return;
            }

            _name.text = province.Name;
            _resource.text = $"Resource: {province.Resource}";
            _capital.style.display = province.IsCapital ? DisplayStyle.Flex : DisplayStyle.None;
            _panel.style.display = DisplayStyle.Flex;
        }

        private void Hide()
        {
            _panel.style.display = DisplayStyle.None;
        }
    }
}
