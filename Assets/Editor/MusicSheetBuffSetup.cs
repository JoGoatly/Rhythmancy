using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using RhythmWitchClone.Gameplay;

namespace RhythmWitchClone.EditorTools
{
    public static class MusicSheetBuffSetup
    {
        [MenuItem("Tools/Rhythmancy/Configure Music Sheet Buffs")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MusicSheetCatalog>("Assets/Resources/MusicSheetCatalog.asset");
            if (catalog == null) throw new Exception("Music sheet catalog missing");
            var all = catalog.AllSheets.ToList();
            var shield = Example("DefenseShield", "def-shield", "Lied des Schutzes");
            if (!all.Contains(shield)) all.Add(shield);
            var healing = Example("DefenseFullHeal", "def-full-heal", "Lied der Heilung");
            if (!all.Contains(healing)) all.Add(healing);
            catalog.attack.sheets = all.Where(s => s.sheetClass == MusicSheetClass.ATK).ToArray();
            catalog.defense.sheets = all.Where(s => s.sheetClass == MusicSheetClass.DEF).ToArray();
            catalog.special.sheets = all.Where(s => s.sheetClass == MusicSheetClass.SPC).ToArray();
            catalog.sheets = new MusicSheetDefinition[0];
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Validate(catalog);
            Debug.Log("MUSIC_SHEET_BUFF_SETUP_OK: ATK/red, DEF/blue, SPC/orange; shield 50%/5s/30 mana, full heal/70 mana.");
        }
        static MusicSheetDefinition Example(string filename, string id, string label)
        {
            string path = "Assets/Resources/" + filename + ".asset";
            var sheet = AssetDatabase.LoadAssetAtPath<MusicSheetDefinition>(path);
            if (sheet != null) return sheet; // Preserve inspector balancing on subsequent runs.
            sheet = ScriptableObject.CreateInstance<MusicSheetDefinition>();
            sheet.id = id;
            sheet.displayName = label;
            sheet.sheetClass = MusicSheetClass.DEF;
            sheet.availableFromStart = true;
            sheet.artwork = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/HUD/DEF_Boost-HUD.png");
            sheet.manaDrainPerSecond = 0;
            bool shield = id == "def-shield";
            sheet.activation = shield ? MusicSheetActivation.Timed : MusicSheetActivation.Instant;
            sheet.duration = 5;
            sheet.damageReduction = shield ? .5f : 0;
            sheet.healToFull = !shield;
            sheet.activationManaCost = shield ? 30 : 70;
            sheet.description = shield ? "50 % weniger erlittener Schaden für 5 Sekunden." : "Füllt sofort alle Lebenspunkte auf.";
            AssetDatabase.CreateAsset(sheet, path);
            return sheet;
        }
        public static void Validate(MusicSheetCatalog catalog)
        {
            foreach (MusicSheetClass kind in Enum.GetValues(typeof(MusicSheetClass)))
            {
                var group = kind == MusicSheetClass.ATK ? catalog.attack : kind == MusicSheetClass.DEF ? catalog.defense : catalog.special;
                if (group == null || group.sheets.Length == 0 || group.sheets.Any(s => s == null || s.sheetClass != kind))
                    throw new Exception("Invalid category " + kind);
                if (catalog.GetStarter(kind) == null) throw new Exception("Missing starter " + kind);
            }
            var all = catalog.AllSheets.ToArray();
            if (all.Any(s => string.IsNullOrWhiteSpace(s.id)) || all.Select(s => s.id).Distinct().Count() != all.Length)
                throw new Exception("Missing or duplicate sheet IDs");
        }
    }
}
