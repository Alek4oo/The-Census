using Census.Game;
using Census.Game.Map;
using Census.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Census.Editor
{
    /// <summary>
    /// Menu Census → Setup Map Scene: builds the map part of Main.unity (map sprite with MapView,
    /// camera, GameBootstrap, province panel). Safe to run again: it reuses objects that already exist.
    /// </summary>
    public static class MapSceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string MapPath = "Assets/_Project/Art/Map/provinces_id.png";
        private const string UnlitMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string ThemePath = "Assets/_Project/UI/CensusTheme.tss";
        private const string PanelSettingsPath = "Assets/_Project/UI/PanelSettings.asset";
        private const string ProvincePanelPath = "Assets/_Project/UI/ProvincePanel.uxml";

        [MenuItem("Census/Setup Map Scene")]
        public static void Setup()
        {
            // Re-import so MapTextureImporter applies its settings to the existing file.
            AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceUpdate);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapPath);
            if (sprite == null)
            {
                Debug.LogError($"No sprite at {MapPath}. Is the texture imported as a Sprite?");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var map = FindOrCreate("Map");
            var renderer = map.GetComponent<SpriteRenderer>();
            if (renderer == null) // not "??": Unity objects use their own null check
                renderer = map.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            if (unlit != null)
                renderer.sharedMaterial = unlit; // unlit: colours are shown exactly, no 2D lights needed
            map.transform.position = Vector3.zero;
            var mapView = map.GetComponent<MapView>();
            if (mapView == null)
                mapView = map.AddComponent<MapView>();

            var game = FindOrCreate("Game");
            if (game.GetComponent<GameBootstrap>() == null)
                game.AddComponent<GameBootstrap>();

            var camera = Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                var camObject = FindOrCreate("Main Camera");
                camObject.tag = "MainCamera";
                camera = camObject.AddComponent<Camera>();
            }
            camera.orthographic = true;
            camera.orthographicSize = sprite.bounds.extents.y; // whole map height fits on screen
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = Color.black;

            SetupProvincePanel(mapView);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Map scene ready: {sprite.texture.width}x{sprite.texture.height} px map in {ScenePath}");
        }

        private static void SetupProvincePanel(MapView mapView)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ProvincePanelPath);
            if (tree == null)
            {
                Debug.LogError($"No UXML at {ProvincePanelPath}.");
                return;
            }

            var ui = FindOrCreate("UI");
            var document = ui.GetComponent<UIDocument>();
            if (document == null)
                document = ui.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreatePanelSettings();
            document.visualTreeAsset = tree;

            var controller = ui.GetComponent<ProvincePanelController>();
            if (controller == null)
                controller = ui.AddComponent<ProvincePanelController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("mapView").objectReferenceValue = mapView;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PanelSettings LoadOrCreatePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings != null)
                return settings;

            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (settings.themeStyleSheet == null)
                Debug.LogWarning($"No theme at {ThemePath}: UI text may not show.");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static GameObject FindOrCreate(string name)
        {
            var existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }
    }
}
