using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Core;
using RhythmWitchClone.Save;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    [InitializeOnLoad]
    public static class MusicSheetBuffRuntimeChecks
    {
        const string Pending = "Rhythmancy.MusicSheetBuffTests";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static double started;
        static MusicSheetBuffRuntimeChecks() { started = EditorApplication.timeSinceStartup; EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new Exception("Batch-only Play Mode checks");
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial Level.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Isolate()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            SaveSystem.EditorTestDirectory = Path.Combine(Path.GetTempPath(), "RhythmancyBuffTests-" + Guid.NewGuid().ToString("N"));
            GameSession.StartNewSaveSlot(0);
            Time.captureDeltaTime = 1f / 60;
        }
        static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        static void Call(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, Private).Invoke(obj, args);
        static T Get<T>(object obj, string field) => (T)obj.GetType().GetField(field, Private).GetValue(obj);
        static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj, value);
        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (EditorApplication.timeSinceStartup - started > 90) { Finish(new Exception("Play Mode timeout")); return; }
            if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
            try { Test(); Finish(null); }
            catch (Exception error) { Finish(error); }
        }
        static void Test()
        {
            if (AchievementManager.Instance != null) Object.DestroyImmediate(AchievementManager.Instance.gameObject);
            var player = Object.FindFirstObjectByType<PlayerController>();
            var character = player.GetComponent<MainCharacter>();
            var cards = player.GetComponent<CardAbilityController>();
            MusicSheetBuffSetup.Validate(character.musicSheets);
            var shield = character.musicSheets.Find("def-shield");
            var healing = character.musicSheets.Find("def-full-heal");
            Check(shield != null && healing != null && shield.sheetClass == MusicSheetClass.DEF && healing.sheetClass == MusicSheetClass.DEF, "DEF examples missing/misclassified");
            Check(shield.activationManaCost == 30 && healing.activationManaCost == 70, "Incorrect requested mana costs");
            foreach (MusicSheetClass kind in Enum.GetValues(typeof(MusicSheetClass)))
            {
                var color = character.musicSheets.GetStarter(kind).CategoryColor;
                Check(kind == MusicSheetClass.DEF ? color.b > color.r : kind == MusicSheetClass.ATK ? color.r > color.g && color.g < .2f : color.r > color.g && color.g > .3f,
                    "Category color mismatch " + kind);
            }
            Check(character.TryEquipSheet(shield.id), "Cannot equip shield");
            Set(cards, "_currentMana", 100f);
            player.Heal(player.MaxHealth);
            Call(cards, "ToggleCard", 0);
            Check(cards.CurrentMana == 70, "Shield does not charge exactly 30 mana");
            int hp = player.CurrentHealth; player.TakeDamage(20);
            Check(player.CurrentHealth == hp - 10, "Shield does not reduce real damage by 50%");
            Call(cards, "UpdateActiveDuration", 0f);
            Check(Get<float>(player, "_damageReductionPercent") == .5f, "Paused timer expired");
            Call(cards, "UpdateActiveDuration", 4.99f);
            Check(Get<float>(player, "_damageReductionPercent") == .5f, "Shield expires before five seconds");
            Call(cards, "UpdateActiveDuration", .02f);
            hp = player.CurrentHealth; player.TakeDamage(20);
            Check(player.CurrentHealth == hp - 20 && Get<int>(cards, "_activeCardIndex") == -1, "Shield remains after expiration");

            Set(cards, "_currentMana", 30f); Call(cards, "ToggleCard", 0); Call(cards, "UpdateMana");
            Check(cards.CurrentMana == 0 && Get<float>(player, "_damageReductionPercent") == .5f, "Prepaid shield fails at exact mana cost");
            Call(cards, "ToggleCard", 1);
            Check(Get<float>(player, "_damageReductionPercent") == .5f, "Rejected switch removes paid buff");
            Call(cards, "DeactivateCurrentCard");
            Set(cards, "_currentMana", 29f); Call(cards, "ToggleCard", 0);
            Check(cards.CurrentMana == 29 && Get<float>(player, "_damageReductionPercent") == 0, "Unaffordable shield applied or charged");

            Check(character.TryEquipSheet(healing.id), "Cannot equip full heal");
            Set(cards, "_currentMana", 69f); hp = player.CurrentHealth;
            Call(cards, "ToggleCard", 0);
            Check(player.CurrentHealth == hp && cards.CurrentMana == 69, "Unaffordable healing applied or charged");
            Set(cards, "_currentMana", 100f); Call(cards, "ToggleCard", 0);
            Check(player.CurrentHealth == player.MaxHealth && cards.CurrentMana == 30 && Get<int>(cards, "_activeCardIndex") == -1,
                "Full heal is not instantaneous or charges wrong cost");
            player.TakeDamage(20); hp = player.CurrentHealth; Call(cards, "UpdateDefenseHealing");
            Check(player.CurrentHealth == hp, "Instant heal repeats");
            Set(cards, "_currentMana", 70f); Call(cards, "ToggleCard", 0);
            Check(cards.CurrentMana == 0 && player.CurrentHealth == player.MaxHealth, "Full heal fails at exactly 70 mana");

            // Asset-only balancing: same production controller, different data values.
            var custom = Object.Instantiate(shield);
            custom.id = "test-custom-shield"; custom.damageReduction = .25f; custom.duration = 2; custom.activationManaCost = 15;
            var catalog = Object.Instantiate(character.musicSheets);
            catalog.sheets = new[] { custom }; character.musicSheets = catalog;
            Check(character.TryEquipSheet(custom.id), "Cannot equip customized asset");
            Set(cards, "_currentMana", 100f); Call(cards, "ToggleCard", 0);
            hp = player.CurrentHealth; player.TakeDamage(20);
            Check(player.CurrentHealth == hp - 15 && cards.CurrentMana == 85, "Edited asset values not applied");
            Call(cards, "UpdateActiveDuration", 2.01f);
            Check(Get<float>(player, "_damageReductionPercent") == 0, "Edited asset duration ignored");
            Call(cards, "ToggleCard", 0); Call(cards, "ToggleCard", 1);
            Check(Get<float>(player, "_damageReductionPercent") == 0 && Get<int>(player, "_auraDamageBonus") == 15, "ATK switch leaks defense or loses starter bonus");
            Call(cards, "OnDisable");
            Check(Get<int>(player, "_auraDamageBonus") == 0, "Disabling controller leaks buffs");
            Set(cards, "_currentMana", 100f); Call(cards, "TriggerSpecialCard");
            Check(cards.CurrentMana == 0 && GameObject.Find("AuraRing") != null, "SPC regression");
            Check(shield.EffectDescription.Contains("5") && healing.EffectDescription.Contains("volle Lebenspunkte"), "Generated descriptions mismatch assets");
        }
        static void Finish(Exception error)
        {
            SessionState.SetBool(Pending, false);
            Directory.CreateDirectory("Captures");
            string report = error == null
                ? "PASS Unity Play Mode: all three categories/colors and grouped lists; DEF shield 50% damage reduction for 5s, 30 mana; instant full heal for 70 mana; exact/insufficient mana; expiration, pause delta, switching and disable cleanup; modified asset values (25%/2s/15 mana) applied without controller changes; starter ATK and SPC preserved. Saves isolated in a temporary directory."
                : "FAIL: " + error;
            File.WriteAllText("Captures/music-sheet-buff-tests.txt", report);
            Debug.Log(report);
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
