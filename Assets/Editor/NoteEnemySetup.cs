using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Levels;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    public static class NoteEnemySetup
    {
        const string Art = "Assets/Art/Handdrawn/Notengegner/";
        static readonly string[] Names = { "Viertelnote", "Achtelnote", "Notenpaar", "Notenschluessel" };
        static readonly string[] Paths = { "Assets/Prefabs/LightEnemy.prefab", "Assets/Prefabs/AchtelnoteEnemy.prefab", "Assets/Prefabs/NotenpaarEnemy.prefab", "Assets/Prefabs/NotenschluesselEnemy.prefab" };
        static readonly float[] Speeds = { 1.6f, 3.2f, 3.2f, 1.1f };
        static readonly int[] Damage = { 10, 6, 16, 25 };
        static readonly int[] Health = { 50, 30, 75, 140 };
        static readonly float[] Heights = { 1.5f, 1.1f, 1.65f, 2.2f };
        static readonly float[] Cooldowns = { 1.2f, .6f, 1.2f, 2.4f };
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/Rhythmancy/Configure Note Enemies")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh();
                var prefabs = new GameObject[4];
                for (int i = 0; i < 4; i++)
                {
                    var root = PrefabUtility.LoadPrefabContents(File.Exists(Paths[i]) ? Paths[i] : Paths[0]);
                    try
                    {
                        root.name = Names[i] + "Enemy";
                        root.transform.position = Vector3.zero;
                        Configure(root.GetComponent<EnemyController>(), i, false);
                        prefabs[i] = PrefabUtility.SaveAsPrefabAsset(root, Paths[i]);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                var roster = AssetDatabase.LoadAssetAtPath<NoteEnemyRoster>("Assets/Resources/NoteEnemyRoster.asset");
                if (roster == null)
                {
                    roster = ScriptableObject.CreateInstance<NoteEnemyRoster>();
                    AssetDatabase.CreateAsset(roster, "Assets/Resources/NoteEnemyRoster.asset");
                }
                roster.prefabs = prefabs;
                EditorUtility.SetDirty(roster);
                foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
                {
                    var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid));
                    bool changed = false;
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var manager in root.GetComponentsInChildren<LevelManager>(true))
                        {
                            var serialized = new SerializedObject(manager);
                            var variants = serialized.FindProperty("tutorialEnemyVariants");
                            variants.arraySize = 4;
                            for (int i = 0; i < 4; i++) variants.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                            serialized.ApplyModifiedPropertiesWithoutUndo();
                            changed = true;
                        }
                        foreach (var enemy in root.GetComponentsInChildren<EnemyController>(true))
                        {
                            // The lesson's stationary practice enemy keeps its scripted stats/identity.
                            Configure(enemy, 0, scene.name == "Tutorial");
                            changed = true;
                        }
                    }
                    if (changed) EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
                Validate(prefabs);
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Capture(prefabs);
                Debug.Log("PASS Note enemies: four prefabs, visuals, stats, colliders, damage and five-wave progression.");
            }
            finally { if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }

        static void Configure(EnemyController enemy, int index, bool keepStats)
        {
            var billboard = enemy.GetComponentInChildren<BillboardSprite>(true);
            if (billboard == null) throw new Exception("Enemy has no billboard: " + enemy.name);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + Names[index] + ".png");
            if (texture == null) throw new Exception("Missing enemy drawing: " + Names[index]);
            float height = Heights[index], width = height * texture.width / texture.height;
            var visual = billboard.transform;
            visual.localScale = new Vector3(width, height, 1);
            visual.localPosition = Vector3.up * (height * .5f);
            var b = new SerializedObject(billboard);
            b.FindProperty("texture").objectReferenceValue = texture;
            b.FindProperty("tiltFrequency").floatValue = index == 3 ? 4 : index == 0 ? 6 : 12;
            b.ApplyModifiedPropertiesWithoutUndo();
            string materialPath = Art + Names[index] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            visual.GetComponent<Renderer>().sharedMaterial = material;
            // Only the fitted character capsule collides; the billboard must not be a wall.
            var meshCollider = visual.GetComponent<MeshCollider>();
            if (meshCollider != null) meshCollider.enabled = false;
            var capsule = enemy.GetComponent<CharacterController>();
            capsule.height = height;
            capsule.radius = Mathf.Min(width * .28f, height * .3f);
            capsule.center = Vector3.up * (height * .5f);
            capsule.stepOffset = Mathf.Min(.25f, height * .2f);
            var data = new SerializedObject(enemy);
            data.FindProperty("visualTransform").objectReferenceValue = visual;
            if (!keepStats)
            {
                data.FindProperty("moveSpeed").floatValue = Speeds[index];
                data.FindProperty("damage").intValue = Damage[index];
                data.FindProperty("maxHealth").intValue = Health[index];
                data.FindProperty("attackCooldown").floatValue = Cooldowns[index];
                data.FindProperty("attackRange").floatValue = capsule.radius + .65f;
                data.FindProperty("hitLaunchForce").floatValue = index == 3 ? 7 : 14;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Require(bool valid, string message)
        {
            if (!valid) throw new Exception("Note enemy validation: " + message);
        }

        static void Validate(GameObject[] prefabs)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial Level.unity");
            for (int i = 0; i < 4; i++)
            {
                var instance = Object.Instantiate(prefabs[i]);
                try
                {
                    var enemy = instance.GetComponent<EnemyController>();
                    var data = new SerializedObject(enemy);
                    Require(data.FindProperty("moveSpeed").floatValue == Speeds[i], "speed " + Names[i]);
                    Require(data.FindProperty("damage").intValue == Damage[i], "damage " + Names[i]);
                    Require(data.FindProperty("maxHealth").intValue == Health[i], "health " + Names[i]);
                    Require(data.FindProperty("visualTransform").objectReferenceValue != null, "visual reference");
                    var capsule = instance.GetComponent<CharacterController>();
                    Require(Mathf.Abs(capsule.center.y - capsule.height / 2) < .001f, "feet/collider alignment");
                    var visual = instance.GetComponentInChildren<BillboardSprite>();
                    var texture = new SerializedObject(visual).FindProperty("texture").objectReferenceValue as Texture2D;
                    Require(texture != null && texture.name == Names[i], "drawing " + Names[i]);
                    Require(Mathf.Abs(visual.transform.localScale.x / visual.transform.localScale.y - (float)texture.width / texture.height) < .001f, "aspect ratio");
                    typeof(EnemyController).GetMethod("Awake", Private).Invoke(enemy, null);
                    typeof(EnemyController).GetMethod("Start", Private).Invoke(enemy, null);
                    enemy.TakeDamage(7, instance.transform.position + Vector3.back);
                    Require((int)typeof(EnemyController).GetField("_currentHealth", Private).GetValue(enemy) == Health[i] - 7, "runtime damage " + Names[i]);
                }
                finally { Object.DestroyImmediate(instance); }
            }
            var host = new GameObject("WaveValidation");
            try
            {
                var manager = host.AddComponent<LevelManager>();
                typeof(LevelManager).GetField("tutorialEnemyVariants", Private).SetValue(manager, prefabs);
                for (int wave = 1; wave <= 5; wave++)
                {
                    var level = (LevelManager.Level)typeof(LevelManager).GetMethod("CreateTutorialWave", Private).Invoke(manager, new object[] { prefabs[0], wave });
                    Require(level.enemies.Sum(e => e.count) == wave, "wave count");
                    Require(level.enemies.Count(e => e.enemyPrefab == prefabs[3]) == (wave == 5 ? 1 : 0), "elite introduction");
                    if (wave >= 3) Require(level.enemies.Any(e => e.enemyPrefab == prefabs[2]), "pair introduction");
                }
                typeof(LevelManager).GetField("tutorialEnemyVariants", Private).SetValue(manager, new GameObject[0]);
                var fallback = (LevelManager.Level)typeof(LevelManager).GetMethod("CreateTutorialWave", Private).Invoke(manager, new object[] { prefabs[0], 5 });
                Require(fallback.enemies.Select(e => e.enemyPrefab).Distinct().Count() == 4, "empty scene roster loads all four defaults");
            }
            finally { Object.DestroyImmediate(host); }
        }

        static void Capture(GameObject[] prefabs)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 1.2f, -10);
            camera.orthographic = true; camera.orthographicSize = 2.1f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.88f, .85f, .75f);
            for (int i = 0; i < 4; i++)
            {
                var instance = Object.Instantiate(prefabs[i], new Vector3(-3.9f + i * 2.6f, 0, 0), Quaternion.identity);
                instance.name = Names[i];
            }
            var target = new RenderTexture(1600, 600, 24);
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(1600, 600, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 600), 0, 0); image.Apply();
            Directory.CreateDirectory("Captures");
            File.WriteAllBytes("Captures/note-enemy-lineup.png", image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null;
            Object.DestroyImmediate(image); Object.DestroyImmediate(target);
        }
    }
}
