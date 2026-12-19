using System.IO;
using System.Linq;
using Census.Core.Data;
using Census.Core.Model;
using UnityEditor;
using UnityEngine;

namespace Census.Editor
{
    /// <summary>
    /// Menu Census → Validate Map: checks provinces_id.png against provinces.json and writes the
    /// result to the Console (unknown colours, provinces without pixels, neighbour mismatches).
    /// </summary>
    public static class MapValidationMenu
    {
        private const string MapPath = "Assets/_Project/Art/Map/provinces_id.png";

        [MenuItem("Census/Validate Map")]
        public static void Validate()
        {
            ProvinceRegistry provinces;
            try
            {
                var json = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Data", "provinces.json"));
                provinces = ProvinceLoader.Load(json);
            }
            catch (DataValidationException e)
            {
                Debug.LogError(e.Message);
                return;
            }
            catch (IOException e)
            {
                Debug.LogError($"Cannot read provinces.json: {e.Message}");
                return;
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
            if (texture == null || !texture.isReadable)
            {
                Debug.LogError($"{MapPath} is missing or not readable (Read/Write must be on).");
                return;
            }

            var keys = texture.GetPixels32().Select(p => ProvinceMap.ColorKey(p.r, p.g, p.b)).ToArray();
            var map = new ProvinceMap(texture.width, texture.height, keys, provinces);
            var report = MapValidator.Validate(map);
            var contacts = map.ProvinceContacts().Count;

            if (report.IsValid)
            {
                Debug.Log($"Map OK: {provinces.Count} provinces, {contacts} neighbour pairs, " +
                          $"{texture.width}x{texture.height} px. Map and provinces.json agree.");
                return;
            }

            var problems = report.Problems();
            Debug.LogError($"Map has {problems.Count} problem(s):\n- " + string.Join("\n- ", problems));
        }
    }
}
