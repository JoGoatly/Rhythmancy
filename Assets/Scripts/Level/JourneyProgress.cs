using RhythmWitchClone.Core;
using RhythmWitchClone.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RhythmWitchClone.Levels
{
    public static class JourneyProgress
    {
        public const string MapScene = "Reisekarte";
        public static readonly string[] Scenes = { "Tutorial Level", "Stage2", "Stage3", "Stage4", "Stage5" };
        public static readonly string[] Names = { "Erste Melodie", "Wald der Klänge", "Wilder Rhythmus", "Alte Harmonie", "Finales Crescendo" };
        public static bool OpenShopOnArrival;
        public static int Index(string scene) => System.Array.IndexOf(Scenes, scene);
        public static bool Completed(int index) => GameSession.IsLevelCompleted("journey_stage_" + index) ||
            (index == 0 && GameSession.IsLevelCompleted("level_completed_0_0"));
        public static bool Unlocked(int index) => index >= 0 && index < Scenes.Length && (index == 0 || Completed(index - 1));
        public static void Complete(string scene)
        {
            int index = Index(scene);
            if (index < 0 || Completed(index)) return;
            GameSession.MarkLevelCompleted("journey_stage_" + index);
            GameSession.AddMusicMedallions(100 + index * 50);
            if (index == 0) OpenShopOnArrival = true;
        }
        public static void EnsureManager()
        {
            if (LevelManager.Instance == null)
            {
                var prefab = Resources.Load<GameObject>("JourneyLevelManager");
                if (prefab != null) Object.Instantiate(prefab);
            }
        }
        public static bool SaveMap(out string error)
        {
            error = null;
            if (GameSession.SelectedSaveSlot < 0) return true;
            var data = new SaveData { exists = true, sceneName = MapScene };
            GameSession.WriteToSaveData(data);
            if (SaveSystem.Save(GameSession.SelectedSaveSlot, data)) return true;
            error = SaveSystem.LastError; return false;
        }
        public static void ReturnToMap() { Time.timeScale = 1; SceneManager.LoadScene(MapScene); }
    }
}
