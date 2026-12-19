using UnityEngine;
using UnityEngine.InputSystem;

namespace Census.Game.Map
{
    /// <summary>
    /// Map camera: WASD or arrow keys and middle-mouse drag to move, mouse wheel to zoom towards
    /// the cursor. Zoom and position are clamped so the camera never shows space outside the map.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapCameraController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer map;
        [SerializeField] private MapView mapView;

        [Tooltip("Keyboard speed in screen heights per second.")]
        [SerializeField] private float keyboardSpeed = 0.8f;

        [Tooltip("How much one wheel notch zooms (0.15 = 15%).")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float zoomStep = 0.15f;

        [Tooltip("Smallest orthographic size (most zoomed in), in world units.")]
        [SerializeField] private float minSize = 0.75f;

        private Camera _camera;
        private float _maxSize;

        private void Start()
        {
            _camera = GetComponent<Camera>();
            if (mapView == null)
                mapView = FindFirstObjectByType<MapView>();
            if (map == null && mapView != null)
                map = mapView.GetComponent<SpriteRenderer>();
            if (map == null)
            {
                Debug.LogError("MapCameraController: no map SpriteRenderer, camera control is disabled.");
                enabled = false;
                return;
            }

            _maxSize = map.bounds.extents.y; // most zoomed out: the whole map height
            _camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize, minSize, _maxSize);
            ClampPosition();
        }

        private void Update()
        {
            MoveWithKeyboard(Keyboard.current);

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.middleButton.isPressed)
                    Drag(mouse.delta.ReadValue());

                var scroll = mouse.scroll.ReadValue().y;
                var pointer = mouse.position.ReadValue();
                if (scroll != 0f && (mapView == null || !mapView.IsPointerOverUi(pointer)))
                    ZoomAt(pointer, scroll);
            }

            ClampPosition();
        }

        private void MoveWithKeyboard(Keyboard keyboard)
        {
            if (keyboard == null)
                return;

            var direction = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x -= 1f;
            if (direction == Vector2.zero)
                return;

            // Speed scales with zoom, so it feels the same at every zoom level.
            var screenHeight = _camera.orthographicSize * 2f;
            var step = direction.normalized * (keyboardSpeed * screenHeight * Time.unscaledDeltaTime);
            transform.position += (Vector3)step;
        }

        private void Drag(Vector2 pixelDelta)
        {
            // The map follows the cursor: move the camera the opposite way, in world units.
            var unitsPerPixel = _camera.orthographicSize * 2f / Screen.height;
            transform.position -= (Vector3)(pixelDelta * unitsPerPixel);
        }

        private void ZoomAt(Vector2 screenPosition, float scroll)
        {
            var before = _camera.ScreenToWorldPoint(screenPosition);
            var factor = scroll > 0f ? 1f - zoomStep : 1f / (1f - zoomStep); // wheel up = zoom in
            _camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize * factor, minSize, _maxSize);
            var after = _camera.ScreenToWorldPoint(screenPosition);

            // Keep the point under the cursor in the same place on screen.
            var shift = before - after;
            shift.z = 0f;
            transform.position += shift;
        }

        private void ClampPosition()
        {
            var bounds = map.bounds;
            var halfHeight = _camera.orthographicSize;
            var halfWidth = halfHeight * _camera.aspect;
            var position = transform.position;

            // If the view is wider (or taller) than the map, centre the map on that axis.
            position.x = bounds.size.x > halfWidth * 2f
                ? Mathf.Clamp(position.x, bounds.min.x + halfWidth, bounds.max.x - halfWidth)
                : bounds.center.x;
            position.y = bounds.size.y > halfHeight * 2f
                ? Mathf.Clamp(position.y, bounds.min.y + halfHeight, bounds.max.y - halfHeight)
                : bounds.center.y;

            transform.position = position;
        }
    }
}
