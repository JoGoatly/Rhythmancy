using System;
using UnityEditor;
using UnityEngine;
using RhythmWitchClone.Gameplay;

namespace RhythmWitchClone.EditorTools
{
    [CustomEditor(typeof(MainCharacter))]
    public class MainCharacterSheetInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var character = (MainCharacter)target;
            if (character.musicSheets == null) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Notenblätter im Play-Modus ausprobieren", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                foreach (MusicSheetClass kind in Enum.GetValues(typeof(MusicSheetClass)))
                    foreach (var sheet in character.musicSheets.GetSheets(kind))
                    {
                        if (GUILayout.Button($"{kind}: {sheet.displayName} ausrüsten"))
                            if (!character.TryEquipSheet(sheet.id)) Debug.LogWarning("Dieses Notenblatt ist noch nicht freigeschaltet.", character);
                    }
            }
            EditorGUILayout.HelpBox("Ausrüsten wählt das Lied für die Kategorie. Aktivieren: Fähigkeit 1 = DEF, Fähigkeit 2 = ATK, Spezialfähigkeit = SPC. Play-Modus-Käufe und Ausrüstung können bei regulärem Speichern im Spielstand landen.", MessageType.Info);
        }
    }
}
