using System;
using System.IO;
using System.Linq;
using RhythmWitchClone.Core;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Levels;
using RhythmWitchClone.Save;
using RhythmWitchClone.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    [InitializeOnLoad]
    public static class JourneyRuntimeChecks
    {
        const string Pending="Rhythmancy.JourneyChecks";
        static int step, stage, lastCount;
        static double started, waitUntil;
        static JourneyRuntimeChecks() { started=EditorApplication.timeSinceStartup; EditorApplication.update+=Tick; }
        public static void Run()
        {
            if(!Application.isBatchMode) throw new Exception("Batch checks only");
            EditorSceneManager.OpenScene("Assets/Scenes/Reisekarte.unity"); SessionState.SetBool(Pending,true); EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Isolate()
        {
            if(!SessionState.GetBool(Pending,false)) return;
            SaveSystem.EditorTestDirectory=Path.Combine(Path.GetTempPath(),"JourneyPlayChecks-"+Guid.NewGuid().ToString("N"));
            GameSession.StartNewSaveSlot(0);
        }
        static void Require(bool condition,string error) { if(!condition) throw new Exception(error); }
        static void Tick()
        {
            if(!SessionState.GetBool(Pending,false)) return;
            try
            {
                Require(EditorApplication.timeSinceStartup-started<150,"Journey play timeout");
                if(!EditorApplication.isPlaying || Time.frameCount<5 || EditorApplication.timeSinceStartup<waitUntil) return;
                if(AchievementManager.Instance!=null) Object.DestroyImmediate(AchievementManager.Instance.gameObject);
                var map=Object.FindFirstObjectByType<JourneyMapController>();
                if(step==0)
                {
                    if(map==null || LevelManager.Instance==null) return;
                    Require(map.stages[0].interactable && !map.stages[1].interactable,"Initial map buttons");
                    map.shopButton.onClick.Invoke(); step=1; waitUntil=EditorApplication.timeSinceStartup+.3;
                }
                else if(step==1)
                {
                    var shop=Object.FindFirstObjectByType<ShopController>();
                    Require(shop!=null && shop.embeddedPanel && SceneManager.GetActiveScene().name==JourneyProgress.MapScene,"Shop changed scene");
                    shop.back.onClick.Invoke(); Require(!shop.gameObject.activeSelf && map.mapGroup.interactable,"Shop did not close");
                    map.stages[0].onClick.Invoke(); step=2;
                }
                else if(step==2)
                {
                    if(SceneManager.GetActiveScene().name!="Tutorial Level" || Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Length==0) return;
                    var player=Object.FindFirstObjectByType<PlayerController>(); player.WinLevel();
                    Require(JourneyProgress.Completed(0) && GameSession.MusicMedallions==100,"Tutorial victory progress");
                    JourneyProgress.ReturnToMap(); step=3; waitUntil=EditorApplication.timeSinceStartup+.4;
                }
                else if(step==3)
                {
                    if(map==null) return;
                    var shop=Object.FindFirstObjectByType<ShopController>(); Require(shop!=null,"Tutorial did not open shop on map");
                    shop.Buy(0); Require(GameSession.MusicMedallions==50,"Embedded shop purchase"); shop.Return();
                    stage=1; map.EnterStage(stage); step=4; waitUntil=EditorApplication.timeSinceStartup+.8;
                }
                else if(step==4)
                {
                    if(SceneManager.GetActiveScene().name!=JourneyProgress.Scenes[stage]) return;
                    var root=GameObject.Find("GeneratedLevel"); if(root==null) return;
                    int count=root.GetComponentsInChildren<EnemyController>().Length;
                    Require(count==4*stage+3 && count>lastCount,"Stage difficulty spawn count "+stage+": "+count); lastCount=count;
                    Object.FindFirstObjectByType<PlayerController>().WinLevel(); Require(JourneyProgress.Completed(stage),"Stage win not recorded");
                    Debug.Log("JOURNEY_PLAY_STAGE_OK "+(stage+1)+" enemies="+count);
                    JourneyProgress.ReturnToMap(); step=5; waitUntil=EditorApplication.timeSinceStartup+.4;
                }
                else if(step==5)
                {
                    if(map==null) return;
                    if(stage==4)
                    {
                        Require(SaveSystem.Load(0).sceneName==JourneyProgress.MapScene,"Return checkpoint");
                        Debug.Log("JOURNEY_PLAY_OK: tutorial start, panel open/close, tutorial auto-shop, purchase, four stage loads, increasing enemies, victories and map returns"); Finish(0); return;
                    }
                    stage++; map.EnterStage(stage); step=4; waitUntil=EditorApplication.timeSinceStartup+.8;
                }
            }
            catch(Exception e) { Debug.LogException(e); Finish(1); }
        }
        static void Finish(int code) { SessionState.SetBool(Pending,false); EditorApplication.Exit(code); }
    }
}
