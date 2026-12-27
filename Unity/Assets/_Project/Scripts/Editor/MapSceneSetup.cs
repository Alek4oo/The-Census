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
    /// Menu Census → Setup Map Scene: builds the map part of Main.unity (map sprite with MapView, painter and
    /// highlight, camera with MapCameraController, GameBootstrap, SimulationDriver, province panel, top bar,
    /// resources panel).
    /// Safe to run again: it reuses objects that already exist.
    /// </summary>
    public static class MapSceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string MapPath = "Assets/_Project/Art/Map/provinces_id.png";
        private const string HighlightShaderName = "Census/MapHighlight";
        private const string MapMaterialPath = "Assets/_Project/Art/Map/MapHighlight.mat";
        private const string TerrainPath = "Assets/_Project/Art/Map/map_terrain.png";
        private const string ThemePath = "Assets/_Project/UI/CensusTheme.tss";
        private const string PanelSettingsPath = "Assets/_Project/UI/PanelSettings.asset";
        private const string ProvincePanelPath = "Assets/_Project/UI/ProvincePanel.uxml";
        private const string TopBarPath = "Assets/_Project/UI/TopBar.uxml";
        private const string ResourcesPanelPath = "Assets/_Project/UI/ResourcesPanel.uxml";

        [MenuItem("Census/Setup Map Scene")]
        public static void Setup()
        {
            // Re-import so MapTextureImporter applies its settings to the existing files.
            AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(TerrainPath, ImportAssetOptions.ForceUpdate);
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
            var material = LoadOrCreateMapMaterial();
            if (material != null)
                renderer.sharedMaterial = material; // unlit: colours are shown exactly, no 2D lights needed
            map.transform.position = Vector3.zero;
            var mapView = map.GetComponent<MapView>();
            if (mapView == null)
                mapView = map.AddComponent<MapView>();
            if (map.GetComponent<MapPainter>() == null)
                map.AddComponent<MapPainter>();
            if (map.GetComponent<ProvinceHighlighter>() == null)
                map.AddComponent<ProvinceHighlighter>();

            var game = FindOrCreate("Game");
            var bootstrap = game.GetComponent<GameBootstrap>();
            if (bootstrap == null)
                bootstrap = game.AddComponent<GameBootstrap>();
            var driver = game.GetComponent<SimulationDriver>();
            if (driver == null)
                driver = game.AddComponent<SimulationDriver>();
            var serializedDriver = new SerializedObject(driver);
            serializedDriver.FindProperty("bootstrap").objectReferenceValue = bootstrap;
            serializedDriver.ApplyModifiedPropertiesWithoutUndo();

            var camera = Object.FindAnyObjectByType<Camera>();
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
            var cameraController = camera.GetComponent<MapCameraController>();
            if (cameraController == null)
                cameraController = camera.gameObject.AddComponent<MapCameraController>();
            var serializedCamera = new SerializedObject(cameraController);
            serializedCamera.FindProperty("map").objectReferenceValue = renderer;
            serializedCamera.FindProperty("mapView").objectReferenceValue = mapView;
            serializedCamera.ApplyModifiedPropertiesWithoutUndo();

            SetupProvincePanel(mapView, bootstrap);
            SetupTopBar(bootstrap, driver);
            SetupResourcesPanel(bootstrap);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Map scene ready: {sprite.texture.width}x{sprite.texture.height} px map in {ScenePath}");
        }

        private static void SetupProvincePanel(MapView mapView, GameBootstrap bootstrap)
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
            serialized.FindProperty("bootstrap").objectReferenceValue = bootstrap;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupTopBar(GameBootstrap bootstrap, SimulationDriver driver)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TopBarPath);
            if (tree == null)
            {
                Debug.LogError($"No UXML at {TopBarPath}.");
                return;
            }

            var bar = FindOrCreate("Top Bar");
            var document = bar.GetComponent<UIDocument>();
            if (document == null)
                document = bar.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreatePanelSettings();
            document.visualTreeAsset = tree;

            var controller = bar.GetComponent<TopBarController>();
            if (controller == null)
                controller = bar.AddComponent<TopBarController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("bootstrap").objectReferenceValue = bootstrap;
            serialized.FindProperty("driver").objectReferenceValue = driver;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupResourcesPanel(GameBootstrap bootstrap)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ResourcesPanelPath);
            if (tree == null)
            {
                Debug.LogError($"No UXML at {ResourcesPanelPath}.");
                return;
            }

            var panel = FindOrCreate("Resources Panel");
            var document = panel.GetComponent<UIDocument>();
            if (document == null)
                document = panel.AddComponent<UIDocument>();
            document.panelSettings = LoadOrCreatePanelSettings();
            document.visualTreeAsset = tree;

            var controller = panel.GetComponent<ResourcesPanelController>();
            if (controller == null)
                controller = panel.AddComponent<ResourcesPanelController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("bootstrap").objectReferenceValue = bootstrap;
            serialized.FindProperty("topBar").objectReferenceValue = Object.FindAnyObjectByType<TopBarController>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material LoadOrCreateMapMaterial()
        {
            var shader = Shader.Find(HighlightShaderName);
            if (shader == null)
            {
                Debug.LogError($"Shader {HighlightShaderName} not found. Did it compile?");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MapMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MapMaterialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            var terrain = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainPath);
            if (terrain == null)
                Debug.LogWarning($"No terrain texture at {TerrainPath}: the map will have no relief or sea colours.");
            material.SetTexture("_TerrainTex", terrain);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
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
