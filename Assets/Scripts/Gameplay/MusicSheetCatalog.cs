using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RhythmWitchClone.Gameplay
{
    [Serializable]
    public class MusicSheetCategory
    {
        public MusicSheetDefinition[] sheets = new MusicSheetDefinition[0];
    }

    [CreateAssetMenu(menuName = "Rhythmancy/Notenblatt-Katalog", fileName = "MusicSheetCatalog")]
    public class MusicSheetCatalog : ScriptableObject
    {
        [Header("Angriff / Rot")] public MusicSheetCategory attack = new MusicSheetCategory();
        [Header("Defense / Blau")] public MusicSheetCategory defense = new MusicSheetCategory();
        [Header("Special / Orange")] public MusicSheetCategory special = new MusicSheetCategory();
        // Legacy assets and integrations remain readable during migration.
        [HideInInspector] public MusicSheetDefinition[] sheets = new MusicSheetDefinition[0];
        public IEnumerable<MusicSheetDefinition> GetSheets(MusicSheetClass kind)
        {
            var group = kind == MusicSheetClass.ATK ? attack : kind == MusicSheetClass.DEF ? defense : special;
            return (group?.sheets ?? new MusicSheetDefinition[0]).Concat(sheets ?? new MusicSheetDefinition[0])
                .Where(s => s != null && s.sheetClass == kind).Distinct();
        }
        public IEnumerable<MusicSheetDefinition> AllSheets => GetSheets(MusicSheetClass.ATK)
            .Concat(GetSheets(MusicSheetClass.DEF)).Concat(GetSheets(MusicSheetClass.SPC));
        public MusicSheetDefinition Find(string id) => string.IsNullOrEmpty(id) ? null : AllSheets.FirstOrDefault(s => s.id == id);
        public MusicSheetDefinition GetStarter(MusicSheetClass sheetClass) => GetSheets(sheetClass).FirstOrDefault(s => s.availableFromStart);
    }
}
