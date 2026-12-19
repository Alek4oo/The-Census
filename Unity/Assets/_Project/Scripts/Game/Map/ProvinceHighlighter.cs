using Census.Core.Model;
using UnityEngine;

namespace Census.Game.Map
{
    /// <summary>
    /// Brightens and outlines the selected province. Listens to MapView.ProvinceSelected and passes
    /// the province id to the Census/MapHighlight shader.
    /// </summary>
    [RequireComponent(typeof(MapView), typeof(SpriteRenderer))]
    public sealed class ProvinceHighlighter : MonoBehaviour
    {
        private static readonly int SelectedIdId = Shader.PropertyToID("_SelectedId");

        private MapView _mapView;
        private Material _material;

        private void OnEnable()
        {
            _mapView = GetComponent<MapView>();
            // .material makes a copy for this renderer, so the material asset is never changed.
            _material = GetComponent<SpriteRenderer>().material;
            if (!_material.HasProperty(SelectedIdId))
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
            _material.SetFloat(SelectedIdId, province == null ? -1f : province.Id);
        }
    }
}
