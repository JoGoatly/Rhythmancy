using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RhythmWitchClone.Core;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Levels;
using RhythmWitchClone.Save;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    [InitializeOnLoad]
    public static class NoteEnemyRuntimeChecks
    {
        const string Pending = "Rhythmancy.NoteEnemyRuntimeChecks";
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly string[] Names = { "Viertelnote", "Achtelnote", "Notenpaar", "Notenschluessel" };
        static readonly int[][] Waves = { new[] {0}, new[] {0,1}, new[] {0,1,2}, new[] {0,1,2,0}, new[] {0,1,2,0,3} };
        static readonly List<string> Results = new List<string>();
        static int scenario = -1, checkedWave;
        static double started;

        static NoteEnemyRuntimeChecks()
        {
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        // Run in an isolated batch project without -quit; exits after real Play Mode checks.
        public static void Run()
        {
            if (!Application.isBatchMode) throw new Exception("Run in an isolated batch project.");
            EditorSceneManager.OpenScene("Assets/Scenes/Menü.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Isolate()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            SaveSystem.EditorTestDirectory = Path.Combine(Path.GetTempPath(), "RhythmancyNoteEnemyTests-" + Guid.NewGuid().ToString("N"));
            GameSession.StartNewSaveSlot(0);
        }

        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            try
            {
                Require(EditorApplication.timeSinceStartup - started < 120, "Play Mode timeout");
                if (!EditorApplication.isPlaying || Time.frameCount < 5 || LevelManager.Instance == null) return;
                // Completing waves must not change the user's global achievements.
                if (AchievementManager.Instance != null) Object.DestroyImmediate(AchievementManager.Instance.gameObject);
                var manager = LevelManager.Instance;
                if (scenario < 0) { NextScenario(manager); return; }
                var root = GameObject.Find("GeneratedLevel");
                if (root == null) return;
                int wave = manager.CurrentWave;
                if (wave == checkedWave)
                {
                    var player = Object.FindFirstObjectByType<PlayerController>();
                    if (checkedWave == 5 && player != null && (bool)typeof(PlayerController).GetField("_hasWonLevel", Fields).GetValue(player))
                    {
                        if (scenario == 2) { Finish(null); return; }
                        NextScenario(manager);
                    }
                    return;
                }
                var enemies = root.GetComponentsInChildren<EnemyController>();
                if (enemies.Length == 0) return;
                Require(wave == checkedWave + 1, "unexpected wave sequence");
                Require(enemies.Length == Waves[wave - 1].Length, "enemy count in wave " + wave);
                var actual = new List<string>();
                foreach (var enemy in enemies)
                {
                    var visual = enemy.GetComponentInChildren<BillboardSprite>();
                    var texture = visual.GetComponent<Renderer>().material.mainTexture;
                    Require(texture != null, "runtime renderer has no texture");
                    actual.Add(texture.name);
                    int role = Array.IndexOf(Names, texture.name);
                    Require(role >= 0, "unexpected runtime texture " + texture.name);
                    Require((int)typeof(EnemyController).GetField("maxHealth", Fields).GetValue(enemy) == new[] {50,30,75,140}[role], "runtime HP role mismatch");
                }
                var expected = Waves[wave - 1].Select(i => Names[i]).OrderBy(s => s);
                Require(actual.OrderBy(s => s).SequenceEqual(expected), "wrong actual wave roster: " + string.Join(",", actual));
                Results.Add("PASS scenario " + scenario + ", wave " + wave + ": " + string.Join(", ", actual));
                checkedWave = wave;
                // Clear real spawned objects so the production coroutine advances naturally.
                foreach (var enemy in enemies) Object.Destroy(enemy.gameObject);
            }
            catch (Exception error) { Finish(error); }
        }

        static void NextScenario(LevelManager manager)
        {
            scenario++; checkedWave = 0;
            if (scenario == 1) typeof(LevelManager).GetField("tutorialEnemyVariants", Fields).SetValue(manager, new GameObject[0]);
            if (scenario == 2)
            {
                var defaults = Resources.Load<NoteEnemyRoster>("NoteEnemyRoster");
                typeof(LevelManager).GetField("tutorialEnemyVariants", Fields).SetValue(manager,
                    new[] {defaults.prefabs[0], null, defaults.prefabs[2]});
            }
            manager.LoadLevel(0, 0);
        }

        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        static void Finish(Exception error)
        {
            SessionState.SetBool(Pending, false);
            Directory.CreateDirectory("Captures");
            string report = error == null ? "PASS: configured, empty and partial rosters; all five real gameplay waves; renderer textures, HP and level victory.\n" + string.Join("\n", Results) : error.ToString();
            File.WriteAllText("Captures/note-enemy-runtime-checks.txt", report);
            Debug.Log(report);
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
