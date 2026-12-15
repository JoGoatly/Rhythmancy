using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Core;
using RhythmWitchClone.Save;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    [InitializeOnLoad]
    public static class ForestCollisionRuntimeChecks
    {
        const string Pending = "Rhythmancy.ForestCollisionChecks";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static int sceneIndex, loadFrame;
        static double started;
        static readonly List<string> Results = new List<string>();
        static ForestCollisionRuntimeChecks() { started = EditorApplication.timeSinceStartup; EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new Exception("Batch-only Play Mode checks");
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Isolate()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            SaveSystem.EditorTestDirectory = Path.Combine(Path.GetTempPath(), "RhythmancyCollisionTests-" + Guid.NewGuid().ToString("N"));
            GameSession.StartNewSaveSlot(0);
            Time.captureDeltaTime = 1f / 60f;
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            try
            {
                Check(EditorApplication.timeSinceStartup - started < 180, "Play Mode timeout");
                if (!EditorApplication.isPlaying || Time.frameCount < loadFrame + 5) return;
                CheckScene();
                sceneIndex++;
                if (sceneIndex == ForestCollisionSetup.Scenes.Length) { Finish(null); return; }
                SceneManager.LoadScene(ForestCollisionSetup.Scenes[sceneIndex]);
                loadFrame = Time.frameCount;
            }
            catch (Exception error) { Finish(error); }
        }
        static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        static void Call(object obj, string method) => obj.GetType().GetMethod(method, Private).Invoke(obj, null);
        static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj, value);
        static void Place(CharacterController actor, Vector3 position)
        {
            actor.enabled = false;
            actor.transform.position = position;
            actor.enabled = true;
            Physics.SyncTransforms();
        }
        static void CheckScene()
        {
            Time.timeScale = 1;
            if (AchievementManager.Instance != null) Object.DestroyImmediate(AchievementManager.Instance.gameObject);
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (!(behaviour is BushSlowZone)) behaviour.enabled = false;
            var root = GameObject.Find("Handdrawn Forest Map").transform;
            int trees = 0, rocks = 0, bushes = 0, decoration = 0;
            foreach (Transform prop in root)
            {
                var drawing = prop.Find("Drawing");
                var renderer = drawing == null ? null : drawing.GetComponent<SpriteRenderer>();
                if (renderer == null) continue;
                string kind = renderer.sprite.name;
                float height = renderer.sprite.bounds.size.y * drawing.lossyScale.y;
                var collider = prop.GetComponent<Collider>();
                if (kind == "Baum") { trees++; Check(collider != null && !collider.isTrigger, "Tree missing solid collider"); }
                else if (kind.StartsWith("Busch")) { bushes++; Check(collider != null && collider.isTrigger && prop.GetComponent<BushSlowZone>() != null, "Bush missing slow trigger"); }
                else if (kind != "Blume" && height >= .6f) { rocks++; Check(collider != null && !collider.isTrigger, "Rock missing solid collider: " + kind); }
                else { decoration++; Check(collider == null, "Small decoration blocks movement"); }
            }
            Check(trees > 0 && rocks > 0 && bushes > 0 && decoration > 0, "Incomplete map coverage");
            var solids = root.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.name != "Walkable ground").ToArray();
            Check(solids.Count(c => c.name == "Forest boundary") == 4, "Missing boundary");
            var all = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled).ToArray();
            foreach (var c in all) c.enabled = false;
            var player = Object.FindFirstObjectByType<PlayerController>();
            var actors = new List<CharacterController> { player.GetComponent<CharacterController>() };
            foreach (string prefab in new[] { "LightEnemy", "AchtelnoteEnemy", "NotenpaarEnemy", "NotenschluesselEnemy" })
            {
                var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefab + ".prefab"));
                foreach (var script in enemy.GetComponentsInChildren<MonoBehaviour>()) script.enabled = false;
                var controller = enemy.GetComponent<CharacterController>();
                controller.enabled = false;
                actors.Add(controller);
            }
            foreach (var actor in actors)
            {
                foreach (var solid in solids)
                {
                    solid.enabled = true;
                    Physics.SyncTransforms();
                    Check(!Physics.GetIgnoreLayerCollision(actor.gameObject.layer, solid.gameObject.layer), "Actor ignores environment layer");
                    Vector3[] directions = solid.name == "Forest boundary"
                        ? (solid.bounds.size.x < solid.bounds.size.z ? new[] {Vector3.right, Vector3.left} : new[] {Vector3.forward, Vector3.back})
                        : new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
                    foreach (var direction in directions)
                    {
                        var center = solid.bounds.center; center.y = solid.bounds.min.y + .05f;
                        float extent = Mathf.Abs(Vector3.Dot(solid.bounds.extents, direction));
                        var start = center - direction * (extent + actor.radius * actor.transform.lossyScale.x + 1);
                        Place(actor, start);
                        CollisionFlags flags = CollisionFlags.None;
                        for (int step = 0; step < 50; step++) flags |= actor.Move(direction * .1f);
                        Check((flags & CollisionFlags.Sides) != 0 && Vector3.Dot(actor.transform.position - center, direction) < 0,
                            actor.name + " passed through " + solid.name);
                        Place(actor, start);
                        actor.Move(direction * (2 * extent + 6));
                        Check(Vector3.Dot(actor.transform.position - center, direction) < 0, "High-speed movement passed through " + solid.name);
                    }
                    actor.enabled = false;
                    solid.enabled = false;
                }
                var free = root.Find("Walkable ground").position + Vector3.up;
                Place(actor, free);
                actor.Move(Vector3.right * 3);
                Check(Mathf.Abs(actor.transform.position.x - free.x - 3) < .02f, "Open ground blocks movement");
                actor.enabled = false;
            }
            // Use the production movement methods and real input to measure the speed change.
            var zone = root.GetComponentInChildren<BushSlowZone>();
            zone.GetComponent<Collider>().enabled = true;
            Physics.SyncTransforms();
            Vector3 bush = zone.transform.position;
            Vector3 open = bush + Vector3.right * 100;
            Check(Mathf.Approximately(BushSlowZone.GetMultiplierAt(bush), .8f), "Incorrect bush factor");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            InputSystem.Update();
            var pc = actors[0];
            Set(player, "_velocity", Vector3.zero);
            Place(pc, open); Call(player, "HandleMovement"); float normal = pc.transform.position.z - open.z;
            Set(player, "_velocity", Vector3.zero);
            Place(pc, bush); Call(player, "HandleMovement"); float slowed = pc.transform.position.z - bush.z;
            Check(normal > 0 && Mathf.Abs(slowed / normal - .8f) < .03f, "Player bush speed mismatch");
            Place(pc, open); Call(player, "HandleMovement");
            Check(Mathf.Abs((pc.transform.position.z - open.z) / normal - 1) < .03f, "Player speed not restored after exiting bush");
            InputSystem.RemoveDevice(keyboard);
            pc.enabled = false;
            foreach (var actor in actors.Skip(1))
            {
                var enemy = actor.GetComponent<EnemyController>(); Set(enemy, "_player", player);
                player.transform.position = open + Vector3.forward * 10;
                Place(actor, open); Call(enemy, "HandleChase"); normal = actor.transform.position.z - open.z;
                player.transform.position = bush + Vector3.forward * 10;
                Place(actor, bush); Call(enemy, "HandleChase"); slowed = actor.transform.position.z - bush.z;
                Check(normal > 0 && Mathf.Abs(slowed / normal - .8f) < .03f, $"Enemy bush speed mismatch: {actor.name}, normal={normal}, slowed={slowed}, dt={Time.deltaTime}, position={bush}, factor={BushSlowZone.GetMultiplierAt(bush)}");
                actor.Move(Vector3.forward * 4);
                Check(actor.transform.position.z > bush.z + 3, "Bush blocks traversal");
                Check(BushSlowZone.GetMultiplierAt(actor.transform.position) == 1, "Slowdown remains outside bush");
                actor.enabled = false;
            }
            zone.enabled = false;
            Check(BushSlowZone.GetMultiplierAt(bush) == 1, "Disabled bush still slows");
            foreach (var c in all) if (c != null) c.enabled = true;
            Results.Add($"PASS {SceneManager.GetActiveScene().name}: {trees} trees, {rocks} rocks, {bushes} bushes, {decoration} non-blocking decorations; {solids.Length} solid colliders tested from multiple sides with player and all four enemy types, including high-speed sweeps; production movement slows to 80% in bushes and recovers outside.");
            Debug.Log(Results.Last());
        }
        static void Finish(Exception error)
        {
            SessionState.SetBool(Pending, false);
            Directory.CreateDirectory("Captures");
            string report = string.Join("\n", Results) + "\n" + (error == null ? "PASS: all seven scenes tested in Unity Play Mode." : "FAIL: " + error);
            File.WriteAllText("Captures/forest-collision-playmode.txt", report);
            Debug.Log(report);
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
