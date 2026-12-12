using System;
using System.IO;
using System.Linq;
using RhythmWitchClone.Core;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Levels;
using RhythmWitchClone.Save;
using RhythmWitchClone.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    public static class JourneyMapSetup
    {
        static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h); return r;
        }
        static Image Image(string name,Transform parent,Sprite sprite,float x,float y,float w,float h)
        { var i=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>(); i.sprite=sprite; i.raycastTarget=false; return i; }
        static TMP_Text Text(string name,Transform parent,string value,float x,float y,float w,float h,float size)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>(); t.font=GameTypography.Body; t.fontSize=size;
            t.text=value; t.color=new Color(1,.93f,.77f); t.alignment=TextAlignmentOptions.Center; t.raycastTarget=false; return t;
        }
        static Button Button(string name,Transform parent,Sprite sprite,float x,float y,float w,float h)
        { var i=Image(name,parent,sprite,x,y,w,h); i.raycastTarget=true; var b=i.gameObject.AddComponent<Button>(); b.targetGraphic=i; return b; }
        static Sprite Sprite(string path)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path); importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single; importer.maxTextureSize=2048; importer.filterMode=FilterMode.Bilinear; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        public static void Run()
        {
            // Preserve the established chapter/environment settings for direct scene starts.
            EditorSceneManager.OpenScene("Assets/Scenes/Menü.unity");
            var manager=Object.FindFirstObjectByType<LevelManager>();
            if(manager==null) throw new Exception("Main menu LevelManager missing");
            var host=new GameObject("JourneyLevelManager"); var copy=host.AddComponent<LevelManager>(); EditorUtility.CopySerialized(manager,copy);
            PrefabUtility.SaveAsPrefabAsset(host,"Assets/Resources/JourneyLevelManager.prefab"); Object.DestroyImmediate(host);
            foreach(var path in new[]{"Assets/Scenes/Menü.unity","Assets/Scenes/MainMenu.unity"})
            {
                var menuScene=EditorSceneManager.OpenScene(path);
                foreach(var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {
                    var data=new SerializedObject(behaviour);
                    foreach(string property in new[]{"newGameScene","savedGameScene","tutorialSceneName","gameSceneName"})
                    { var p=data.FindProperty(property); if(p!=null && p.propertyType==SerializedPropertyType.String) p.stringValue=JourneyProgress.MapScene; }
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.SaveScene(menuScene);
            }
            // Each combat stage is independently editable and uses the existing combat scene as its starting layout.
            for(int stage=0;stage<5;stage++)
            {
                string path="Assets/Scenes/"+JourneyProgress.Scenes[stage]+".unity";
                if(stage>0 && !File.Exists(path)) AssetDatabase.CopyAsset("Assets/Scenes/Tutorial Level.unity",path);
                var scene=EditorSceneManager.OpenScene(path);
                if(Object.FindFirstObjectByType<JourneyStage>()==null) new GameObject("Journey navigation").AddComponent<JourneyStage>();
                EditorSceneManager.SaveScene(scene);
            }
            // Reuse the shop UI as a prefab; no Shop scene is loaded when opening it on the map.
            EditorSceneManager.OpenScene("Assets/Scenes/Shop.unity");
            var shop=Object.FindFirstObjectByType<ShopController>();
            shop.embeddedPanel=true;
            var forest=shop.transform.Find("Shop • 16:9/Enchanted forest"); if(forest!=null) Object.DestroyImmediate(forest.gameObject);
            shop.GetComponent<Canvas>().sortingOrder=100;
            shop.back.GetComponentInChildren<TMP_Text>().text="← Zurück zur Reisekarte";
            var panel=PrefabUtility.SaveAsPrefabAsset(shop.gameObject,"Assets/Prefabs/ShopPanel.prefab");
            var mapScene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Map Camera").AddComponent<Camera>(); camera.backgroundColor=new Color(.07f,.04f,.12f); camera.clearFlags=CameraClearFlags.SolidColor; camera.gameObject.AddComponent<AudioListener>();
            var canvas=new GameObject("Journey map",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1672,941); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var root=Rect("Map layout",canvas.transform,0,0,1672,941); root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f); root.anchoredPosition=Vector2.zero;
            var art=Sprite("Assets/Art/Handdrawn/Zauberhafte Rhythmus-Reisekarte.png");
            var background=Image("Backdrop",root,art,0,0,1672,941); background.color=new Color(.22f,.16f,.28f);
            var map=Image("Travel map",root,art,444,12,805,917);
            var controller=canvas.AddComponent<JourneyMapController>(); controller.mapGroup=canvas.GetComponent<CanvasGroup>(); controller.shopPanelPrefab=panel;
            Text("Title",root,"Deine Reise",35,80,370,75,52);
            Text("Subtitle",root,"Fünf Stages · ein Abenteuer",35,164,370,60,26);
            controller.detail=Text("Progress",root,"Beginne unten links\nmit Stage 1 – dem Tutorial.",45,300,350,330,28);
            controller.wallet=Text("Balance",root,"0 Musik-Medaillons",35,690,370,80,27);
            Text("Hint",root,"Wähle eine freigeschaltete\nStage auf der Karte.",35,800,370,80,24);
            float[] xs={.232f,.663f,.457f,.319f,.75f}; float[] ys={.713f,.687f,.475f,.302f,.205f};
            controller.stages=new Button[5]; controller.statuses=new TMP_Text[5];
            for(int i=0;i<5;i++)
            {
                float x=xs[i]*805, y=ys[i]*917;
                var b=Button("Stage "+(i+1),map.transform,null,x-69,y-48,138,96); b.image.color=Color.clear;
                var colors=b.colors; colors.disabledColor=Color.white; b.colors=colors;
                controller.stages[i]=b;
                var strip=Image("Status backing",map.transform,null,x-91,y+56,182,30); strip.color=new Color(.12f,.06f,.15f,.92f);
                controller.statuses[i]=Text("Stage status",map.transform,i==0?"Tutorial starten":"Noch gesperrt",x-91,y+56,182,30,18);
            }
            var buttonArt=Sprite("Assets/Art/Handdrawn/Shop-Sprites/Button-Lang.png");
            controller.shopButton=Button("Open Shop",root,buttonArt,1280,810,355,72);
            var shopLabel=Text("Label",controller.shopButton.transform,"← Zum Shop",0,10,355,52,32); shopLabel.color=new Color(.18f,.08f,.1f);
            Text("Shop hint",root,"Musik-Medaillons\ngegen dauerhafte\nStat-Verbesserungen",1280,630,355,130,27);
            controller.merchantButton=Button("Merchant on map",map.transform,null,595,400,205,190); controller.merchantButton.image.color=Color.clear;
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            EditorSceneManager.SaveScene(mapScene,"Assets/Scenes/Reisekarte.unity");
            var scenes=EditorBuildSettings.scenes.ToList();
            foreach(string name in JourneyProgress.Scenes.Concat(new[]{JourneyProgress.MapScene}))
            { string path="Assets/Scenes/"+name+".unity"; if(!scenes.Any(s=>s.path==path)) scenes.Add(new EditorBuildSettingsScene(path,true)); }
            EditorBuildSettings.scenes=scenes.ToArray(); AssetDatabase.SaveAssets();
            Validate(); JourneyVisualRefresh.Apply(); Debug.Log("JOURNEY_SETUP_OK");
        }
        public static void CheckAndCapture() { Validate(); Capture(); }
        public static void Validate()
        {
            var snapshot=new SaveData(); GameSession.WriteToSaveData(snapshot); int slot=GameSession.SelectedSaveSlot;
            SaveSystem.EditorTestDirectory="/tmp/journey-tests-"+Guid.NewGuid().ToString("N");
            try
            {
                GameSession.StartNewSaveSlot(0);
                if(!JourneyProgress.Unlocked(0) || JourneyProgress.Unlocked(1)) throw new Exception("Initial locks failed");
                for(int i=0;i<5;i++)
                {
                    if(!EditorBuildSettings.scenes.Any(s=>s.enabled && s.path=="Assets/Scenes/"+JourneyProgress.Scenes[i]+".unity") || !File.Exists("Assets/Scenes/"+JourneyProgress.Scenes[i]+".unity")) throw new Exception("Missing stage scene: "+JourneyProgress.Scenes[i]);
                    if(!JourneyProgress.Unlocked(i)) throw new Exception("Sequential unlock failed");
                    JourneyProgress.Complete(JourneyProgress.Scenes[i]); int balance=GameSession.MusicMedallions;
                    JourneyProgress.Complete(JourneyProgress.Scenes[i]); if(balance!=GameSession.MusicMedallions) throw new Exception("Duplicate reward");
                }
                if(!JourneyProgress.SaveMap(out _)) throw new Exception("Map save failed");
                GameSession.LoadFromSaveData(SaveSystem.Load(0));
                if(!JourneyProgress.Completed(4) || GameSession.MusicMedallions!=1000) throw new Exception("Progress persistence failed");
                if(!ShopUpgrades.TryBuy(0,out _) || SaveSystem.Load(0).sceneName!=JourneyProgress.MapScene) throw new Exception("Map shop purchase failed");
                var shop=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShopPanel.prefab").GetComponent<ShopController>();
                if(!shop.embeddedPanel || shop.cards.Length!=5) throw new Exception("Shop panel invalid");
                Debug.Log("JOURNEY_TESTS_OK: five scene links, sequential unlocks, one-time rewards, persistence, map shop purchases");
            }
            finally { SaveSystem.EditorTestDirectory=null; GameSession.LoadFromSaveData(snapshot); GameSession.SelectSaveSlot(slot); JourneyProgress.OpenShopOnArrival=false; }
        }
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Reisekarte.unity");
            var controller=Object.FindFirstObjectByType<JourneyMapController>(); controller.Refresh();
            var canvas=controller.GetComponent<Canvas>(); var camera=Object.FindFirstObjectByType<Camera>();
            var rt=new RenderTexture(1672,941,24); rt.Create(); camera.targetTexture=rt;
            canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases(); foreach(var t in canvas.GetComponentsInChildren<TMP_Text>()) t.ForceMeshUpdate();
            camera.Render(); RenderTexture.active=rt;
            var image=new Texture2D(1672,941,TextureFormat.RGB24,false); image.ReadPixels(new UnityEngine.Rect(0,0,1672,941),0,0); image.Apply();
            Directory.CreateDirectory("Captures"); File.WriteAllBytes("Captures/journey-map.png",image.EncodeToPNG());
            camera.targetTexture=null; RenderTexture.active=null; rt.Release(); Object.DestroyImmediate(image); Object.DestroyImmediate(rt);
        }
    }
}
