using Census.Game;
using Census.Game.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Census.Editor
{
    /// <summary>
    /// Menu Census → Setup Map Scene: builds the map part of Main.unity (map sprite with MapView,
    /// camera, GameBootstrap). Safe to run again: it reuses objects that already exist.
    /// </summary>
    public static class MapSceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string MapPath = "Assets/_Project/Art/Map/provinces_id.png";
        private const string UnlitMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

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
            if (map.GetComponent<MapView>() == null)
                map.AddComponent<MapView>();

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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Map scene ready: {sprite.texture.width}x{sprite.texture.height} px map in {ScenePath}");
        }

        private static GameObject FindOrCreate(string name)
        {
            var existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }
    }
}
