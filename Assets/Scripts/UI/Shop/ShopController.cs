using System;
using System.Globalization;
using RhythmWitchClone.Core;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Save;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RhythmWitchClone.UI
{
    public static class ShopUpgrades
    {
        public static readonly CharacterStat[] Stats = { CharacterStat.MaxHealth, CharacterStat.AuraDamage, CharacterStat.MoveSpeed, CharacterStat.MaxMana, CharacterStat.ManaRegeneration };
        public static readonly float[] Amounts = { 20, 5, .3f, 20, 1 };
        public static readonly int[] BaseCosts = { 50, 60, 40, 50, 80 };
        public const int MaxLevel = 5;
        public static int Level(int index) => Mathf.Clamp(Mathf.RoundToInt(GameSession.GetCharacterBonus(Stats[index]) / Amounts[index]), 0, MaxLevel);
        public static int Cost(int index) => BaseCosts[index] * (Level(index) + 1);
        public static bool TryBuy(int index, out string message)
        {
            message = "";
            if (index < 0 || index >= Stats.Length) return false;
            if (Level(index) >= MaxLevel) { message = "Maximale Stufe erreicht."; return false; }
            var before = new SaveData();
            GameSession.WriteToSaveData(before);
            if (!GameSession.TryImproveCharacterStat(Stats[index], Amounts[index], Cost(index)))
            { message = "Zu wenige Musik-Medaillons."; return false; }
            if (GameSession.SelectedSaveSlot >= 0)
            {
                var saved = SaveSystem.Load(GameSession.SelectedSaveSlot);
                if (!saved.exists) saved = new SaveData { exists = true, sceneName = RhythmWitchClone.Levels.JourneyProgress.MapScene };
                GameSession.WriteToSaveData(saved);
                if (!SaveSystem.Save(GameSession.SelectedSaveSlot, saved))
                {
                    GameSession.LoadFromSaveData(before);
                    message = "Speichern fehlgeschlagen. Kauf rückgängig gemacht.";
                    return false;
                }
            }
            foreach (var character in UnityEngine.Object.FindObjectsByType<MainCharacter>(FindObjectsSortMode.None)) character.RefreshStats();
            message = GameSession.SelectedSaveSlot >= 0 ? "Verbesserung gekauft und gespeichert!" : "Verbesserung gekauft – aktuell kein Speicherplatz ausgewählt.";
            return true;
        }
    }

    public class ShopController : MonoBehaviour
    {
        [Serializable] public class Card
        {
            public GameObject root;
            public TMP_Text level, value, price, action;
            public Button buy;
        }
        public bool embeddedPanel;
        public Action closed;
        public Card[] cards;
        public Button back;
        public TMP_Text balance, message;
        public Sprite normalButton, selectedButton, unavailableButton, maximumButton;
        public MainCharacterStats baseStats = new MainCharacterStats();
        int lastBalance = -1;
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            for (int i = 0; i < cards.Length; i++) { int index = i; cards[i].buy.onClick.AddListener(() => Buy(index)); }
            back.onClick.AddListener(Return);
            Refresh();
        }
        void Update()
        {
            if (lastBalance != GameSession.MusicMedallions) Refresh();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Return();
        }
        public void Buy(int index)
        {
            ShopUpgrades.TryBuy(index, out string result);
            message.text = result;
            Refresh();
        }
        public void Return()
        {
            Time.timeScale = 1;
            if (embeddedPanel) { gameObject.SetActive(false); closed?.Invoke(); }
            else RhythmWitchClone.Levels.JourneyProgress.ReturnToMap();
        }
        public void Refresh()
        {
            lastBalance = GameSession.MusicMedallions;
            balance.text = lastBalance.ToString("N0", German);
            float[] values = { baseStats.maxHealth, baseStats.auraDamage, baseStats.moveSpeed, baseStats.maxMana, baseStats.manaRegeneration };
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                card.root.SetActive(true);
                int level = ShopUpgrades.Level(i);
                bool max = level >= ShopUpgrades.MaxLevel;
                bool affordable = lastBalance >= ShopUpgrades.Cost(i);
                float current = values[i] + GameSession.GetCharacterBonus(ShopUpgrades.Stats[i]);
                string suffix = i == 4 ? " / s" : "";
                card.level.text = $"{level} / {ShopUpgrades.MaxLevel}";
                card.value.text = current.ToString("0.#", German) + suffix + "  →  " + (current + (max ? 0 : ShopUpgrades.Amounts[i])).ToString("0.#", German) + suffix;
                card.price.text = max ? "MAX" : ShopUpgrades.Cost(i).ToString();
                card.action.text = max ? "Maximale Stufe" : affordable ? "Verbessern" : "Zu wenig Medaillons";
                card.buy.interactable = !max && affordable;
                card.buy.image.sprite = max ? maximumButton : affordable ? selectedButton : unavailableButton;
            }
        }
    }
}
