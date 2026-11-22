using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using RhythmWitchClone.UI;

namespace RhythmWitchClone.EditorTools
{
    public static class GameTypographySetup
    {
        const string Folder = "Assets/Resources/Typography/";

        [MenuItem("Rhythmancy/Apply Fredoka and Baloo 2")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh();
                CreateFont("Fredoka");
                CreateFont("Baloo2");
                var settings = new SerializedObject(TMP_Settings.instance);
                settings.FindProperty("m_defaultFontAsset").objectReferenceValue = GameTypography.Body;
                settings.ApplyModifiedPropertiesWithoutUndo();
                int count = 0;
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        int changed = Apply(root);
                        if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                        count += changed;
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
                {
                    var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid));
                    int changed = scene.GetRootGameObjects().Sum(Apply);
                    if (changed > 0) EditorSceneManager.SaveScene(scene);
                    count += changed;
                }
                AssetDatabase.SaveAssets();
                Debug.Log($"Typography applied: {count} texts. Fredoka headings, Baloo 2 body/UI.");
            }
            finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        static void CreateFont(string family)
        {
            string path = Folder + family + " SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            var source = AssetDatabase.LoadAssetAtPath<Font>(Folder + family + ".ttf");
            if (source == null) throw new Exception("Missing font: " + family);
            if (font == null)
            {
                font = TMP_FontAsset.CreateFontAsset(source, 64, 7, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                font.name = family + " SDF";
                AssetDatabase.CreateAsset(font, path);
                AssetDatabase.AddObjectToAsset(font.material, font);
                foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
            }
            // Keep authored glyphs in builds; dynamic population handles later text.
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // Existing music and achievement symbols are absent from these typefaces.
            font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>
            {
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset")
            };
            string chars = string.Concat(Enumerable.Range(32, 95).Select(i => (char)i)) + "ÄÖÜäöüßéèáà–—…„“”‘’•×÷";
            if (!font.TryAddCharacters(chars, out string missing)) throw new Exception(family + " missing characters: " + missing);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        static int Apply(GameObject root)
        {
            int count = 0;
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                bool heading = GameTypography.IsHeading(text.name) || text.text == "Game Over" || text.text == "Level geschafft!";
                var target = heading ? GameTypography.Heading : GameTypography.Body;
                if (text.font == target) continue;
                text.font = target;
                text.fontSharedMaterial = target.material;
                // Fredoka already has the intended bold weight baked into the font.
                if (heading) text.fontStyle &= ~FontStyles.Bold;
                EditorUtility.SetDirty(text);
                count++;
            }
            foreach (var text in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                var target = AssetDatabase.LoadAssetAtPath<Font>(Folder + (GameTypography.IsHeading(text.name) ? "Fredoka" : "Baloo2") + ".ttf");
                if (text.font == target) continue;
                text.font = target;
                EditorUtility.SetDirty(text);
                count++;
            }
            return count;
        }
    }
}
