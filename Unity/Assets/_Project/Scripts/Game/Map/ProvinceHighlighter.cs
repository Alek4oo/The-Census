using Census.Core.Model;
using UnityEngine;

namespace Census.Game.Map
{
    /// <summary>
    /// Brightens the selected province on the map. Listens to MapView.ProvinceSelected and passes
    /// the province's ID colour to the Census/MapHighlight shader.
    /// </summary>
    [RequireComponent(typeof(MapView), typeof(SpriteRenderer))]
    public sealed class ProvinceHighlighter : MonoBehaviour
    {
        private static readonly int SelectedColorId = Shader.PropertyToID("_SelectedColor");
        private static readonly Vector4 NoSelection = new Vector4(-1f, -1f, -1f, 0f);

        private MapView _mapView;
        private Material _material;

        private void OnEnable()
        {
            _mapView = GetComponent<MapView>();
            // .material makes a copy for this renderer, so the material asset is never changed.
            _material = GetComponent<SpriteRenderer>().material;
            if (!_material.HasProperty(SelectedColorId))
                Debug.LogWarning("ProvinceHighlighter: the map material does not use Census/MapHighlight.");

            _mapView.ProvinceSelected += Highlight;
            Highlight(_mapView.Selected);
        }

        private void OnDisable()
        {
            if (_mapView != null)
                _mapView.ProvinceSelected -= Highlight;
        }

        private void Highlight(Province province)
        {
            // SetVector, not SetColor: SetColor would convert the colour to linear space,
            // but the ID texture is sampled raw (sRGB off).
            _material.SetVector(SelectedColorId, province == null ? NoSelection : ToVector(province.ColorKey));
        }

        private static Vector4 ToVector(int colorKey)
        {
            var r = (colorKey >> 16) & 0xFF;
            var g = (colorKey >> 8) & 0xFF;
            var b = colorKey & 0xFF;
            return new Vector4(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
