using UnityEngine;

namespace RhythmWitchClone.Gameplay
{
    public enum MusicSheetClass { ATK, DEF, SPC }
    public enum MusicSheetActivation { Sustained, Timed, Instant }

    [CreateAssetMenu(menuName = "Rhythmancy/Notenblatt", fileName = "MusicSheet")]
    public class MusicSheetDefinition : ScriptableObject
    {
        [Tooltip("Unique stable ID, stored in save files. Do not change after release.")]
        public string id;
        public string displayName;
        public MusicSheetClass sheetClass;
        [TextArea] public string description;
        public Sprite artwork;
        [Min(0)] public int goldPrice;
        public bool availableFromStart;
        [Tooltip("Optional: replaces scene music while the sheet is active. Empty keeps the existing music.")]
        public AudioClip selectedMusic;

        [Header("ATK / DEF: Wirkungsart")]
        [Tooltip("Sustained: bis zum Abwählen; Timed: begrenzte Dauer; Instant: einmalige Heilung.")]
        public MusicSheetActivation activation;
        [Min(.01f)] public float duration = 5;
        [Min(0)] public float activationManaCost;
        [Tooltip("Bei Aktivierung sofort bis zum maximalen Leben heilen.")]
        public bool healToFull;

        [Header("Aktive ATK-/DEF-Blätter")]
        [Min(0)] public float manaDrainPerSecond = 1;
        [Min(0)] public int auraDamageBonus;
        [Min(0)] public float auraRadiusBonus;
        [Range(0, 1)] public float damageReduction;
        [Min(0)] public int healingAmount;
        [Min(.01f)] public float healingInterval = 2;

        [Header("SPC: einmalige Schockwelle bei vollem Mana")]
        [Min(0)] public float shockwaveRadius = 5;
        [Min(0)] public float knockbackForce = 8;
        [Min(0)] public float stunDuration = 10;
        public Color shockwaveColor = new Color(1, .85f, .2f, 1);
        [Min(.01f)] public float shockwaveVisualDuration = .8f;
        [Min(.01f)] public float selectionPulseDuration = .65f;

        public Color CategoryColor => sheetClass == MusicSheetClass.ATK ? new Color(.85f, .12f, .12f)
            : sheetClass == MusicSheetClass.DEF ? new Color(.12f, .4f, .9f) : new Color(1f, .45f, .05f);

        public string EffectDescription
        {
            get
            {
                if (sheetClass == MusicSheetClass.SPC)
                    return $"Schockwelle: {shockwaveRadius:0.#} m\n{stunDuration:0.#} s betäubt\nNur bei vollem Mana";
                var parts = new System.Collections.Generic.List<string>();
                if (healToFull) parts.Add("Sofort volle Lebenspunkte");
                if (activation == MusicSheetActivation.Instant)
                {
                    if (!healToFull && healingAmount > 0) parts.Add($"Sofort +{healingAmount} HP");
                }
                else
                {
                    if (damageReduction > 0) parts.Add($"-{damageReduction * 100:0.#}% erlittener Schaden");
                    if (auraDamageBonus > 0) parts.Add($"+{auraDamageBonus} Schaden");
                    if (auraRadiusBonus > 0) parts.Add($"+{auraRadiusBonus:0.#} m Reichweite");
                    if (healingAmount > 0) parts.Add($"+{healingAmount} HP alle {healingInterval:0.#} s");
                    parts.Add(activation == MusicSheetActivation.Timed ? $"Dauer: {duration:0.#} s" : "Bis zum Abwählen");
                    if (manaDrainPerSecond > 0) parts.Add($"{manaDrainPerSecond:0.#} Mana/s");
                }
                if (activationManaCost > 0) parts.Add($"Aktivierung: {activationManaCost:0.#} Mana");
                return string.Join("\n", parts);
            }
        }
    }
}
