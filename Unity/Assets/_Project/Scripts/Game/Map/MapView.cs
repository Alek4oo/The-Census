using System;
using Census.Core.Model;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Census.Game.Map
{
    /// <summary>
    /// Turns a mouse click on the map into a Province. Keeps a CPU copy of the ID map
    /// (Core.Model.ProvinceMap) and raises ProvinceSelected; panels and highlighting subscribe
    /// to that event, the map does not know about them.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class MapView : MonoBehaviour
    {
        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private Camera mapCamera;

        /// <summary>Raised on every click on the map: the province, or null for sea and foreign land.</summary>
        public event Action<Province> ProvinceSelected;

        public Province Selected { get; private set; }

        private SpriteRenderer _renderer;
        private ProvinceMap _map;
        private UIDocument[] _uiDocuments = Array.Empty<UIDocument>();

        /// <summary>CPU copy of the ID map, or null if the provinces failed to load.</summary>
        public ProvinceMap Map => _map;

        // Awake, not Start: MapPainter and others read Map in their Start.
        // GameBootstrap loads the provinces in its own Awake, which runs first (execution order -100).
        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (bootstrap == null)
                bootstrap = FindFirstObjectByType<GameBootstrap>();

            if (bootstrap == null || bootstrap.Provinces == null)
            {
                Debug.LogError("MapView: provinces are not loaded, clicking is disabled.");
                enabled = false;
                return;
            }

            // Copy the pixels once. GetPixels32 needs Read/Write enabled (MapTextureImporter does that).
            var texture = _renderer.sprite.texture;
            var pixels = texture.GetPixels32();
            var keys = new int[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
                keys[i] = ProvinceMap.ColorKey(pixels[i].r, pixels[i].g, pixels[i].b);
            _map = new ProvinceMap(texture.width, texture.height, keys, bootstrap.Provinces);
        }

        private void Start()
        {
            if (mapCamera == null)
                mapCamera = Camera.main;
            _uiDocuments = FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            var screenPosition = mouse.position.ReadValue();
            if (IsPointerOverUi(screenPosition))
                return; // the click belongs to a panel, not to the province under it

            Select(ProvinceAtScreen(screenPosition));
        }

        /// <summary>The province under a screen position, or null.</summary>
        public Province ProvinceAtScreen(Vector2 screenPosition)
        {
            // Screen -> world -> the map's local space (so moving or scaling the map still works).
            var world = mapCamera.ScreenToWorldPoint(screenPosition);
            var local = transform.InverseTransformPoint(world);

            // Local position -> 0..1 across the sprite -> pixel. Pixel row 0 is the bottom row.
            var bounds = _renderer.sprite.bounds;
            var u = (local.x - bounds.min.x) / bounds.size.x;
            var v = (local.y - bounds.min.y) / bounds.size.y;
            if (u < 0f || u >= 1f || v < 0f || v >= 1f)
                return null;

            return _map.ProvinceAt((int)(u * _map.Width), (int)(v * _map.Height));
        }

        /// <summary>True if a visible UI Toolkit element is under the screen position.</summary>
        public bool IsPointerOverUi(Vector2 screenPosition)
        {
            foreach (var document in _uiDocuments)
            {
                if (document == null || !document.isActiveAndEnabled)
                    continue;
                var root = document.rootVisualElement;
                if (root?.panel == null)
                    continue;

                // Input System screens have y = 0 at the bottom, UI Toolkit panels at the top.
                var flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
                var panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel, flipped);
                var picked = root.panel.Pick(panelPosition);
                // The document root spans the whole screen; only real elements block the map.
                if (picked != null && picked != root)
                    return true;
            }
            return false;
        }

        private void Select(Province province)
        {
            Selected = province;
            Debug.Log(province != null ? $"Selected province: {province.Name} ({province.Id})" : "No province");
            ProvinceSelected?.Invoke(province);
        }
    }
}
