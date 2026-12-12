using System;
using System.IO;
using System.Linq;
using RhythmWitchClone.Core;
using RhythmWitchClone.Gameplay;
using RhythmWitchClone.Save;
using RhythmWitchClone.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RhythmWitchClone.EditorTools
{
    public static class ShopSceneSetup
    {
        const string Art = "Assets/Art/Handdrawn/Shop-Sprites/";
        static Sprite Sprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.filterMode != FilterMode.Bilinear)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Rect(name, parent, x,y,w,h).gameObject.AddComponent<Image>(); image.sprite = sprite; image.raycastTarget = false; return image;
        }
        static TMP_Text Text(string name, Transform parent, string text, float x,float y,float w,float h,float size, bool light = false)
        {
            var t = Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>(); t.font = GameTypography.Body;
            t.text = text; t.fontSize = size; t.enableAutoSizing = true; t.fontSizeMin = size * .72f; t.fontSizeMax = size;
            t.alignment = TextAlignmentOptions.Center; t.color = light ? new Color(1,.94f,.78f) : new Color(.15f,.08f,.1f); t.raycastTarget = false; return t;
        }
        static Button Button(string name, Transform parent, Sprite sprite, float x,float y,float w,float h)
        {
            var image = Picture(name,parent,sprite,x,y,w,h); image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            var colors = b.colors; colors.highlightedColor = new Color(1, .9f,.65f); colors.disabledColor = Color.white; b.colors = colors; return b;
        }
        [MenuItem("Tools/Rhythmancy/Create Shop Scene")]
        public static void Run()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            var camera = new GameObject("Shop Camera").AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f,.025f,.09f); camera.gameObject.AddComponent<AudioListener>();
            var canvas = new GameObject("Shop Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1672,941); scaler.matchWidthOrHeight = .5f;
            var stage = Rect("Shop • 16:9",canvas.transform,0,0,1672,941);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f,.5f); stage.anchoredPosition = Vector2.zero;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Picture("Enchanted forest",stage,Sprite("Assets/Art/Handdrawn/Menü assets/Background.png"),0,0,1672,941);
            var shade = Picture("Twilight",stage,null,0,0,1672,941); shade.color = new Color(.04f,.025f,.12f,.55f);
            Picture("Illustrated wooden stage",stage,Sprite(Art+"Buehne.png"),65,0,1542,905);
            Text("Shop Title",stage,"Shop",655,40,360,114,80);
            var controller = canvas.AddComponent<ShopController>();
            controller.normalButton = Sprite(Art+"Button-1.png"); controller.selectedButton = Sprite(Art+"Button-Gelb.png");
            controller.unavailableButton = Sprite(Art+"Button-Rot.png"); controller.maximumButton = Sprite(Art+"Button-Grau.png");
            Picture("Wallet",stage,Sprite(Art+"Button-Dunkel.png"),1270,36,310,78);
            var medallion = Sprite("Assets/Art/Handdrawn/HUD/Medaillon.png");
            Picture("Music medallion",stage,medallion,1284,46,54,54).preserveAspect = true;
            controller.balance = Text("Balance",stage,"0",1340,42,224,55,36,true);
            Text("Currency",stage,"Musik-Medaillons",1270,112,310,30,22,true);
            string[] titles = { "Maximales\nLeben", "Angriffsschaden", "Bewegungs-\ntempo", "Maximales\nMana", "Mana-\nRegeneration" };
            string[] descriptions = { "Erhöht deine maximale\nLebensenergie.", "Erhöht den Schaden\ndeiner Aura-Angriffe.", "Erhöht deine\nBewegungsgeschwindigkeit.", "Erhöht deine maximale\nMana-Menge.", "Erhöht, wie schnell\ndu Mana regenerierst." };
            string[] icons = { "Glänzendes Pixel-Herz mit goldenen Strahlen", "Gekreuzte Pixelkunst-Schwerter", "Brauner Flügelstiefel mit Cyan-Bewegungsspuren", "Blauer Mana-Trank mit Glitzersternchen", "Mana-Regeneration mit blauem Trank" };
            controller.cards = new ShopController.Card[5];
            for(int i=0;i<5;i++)
            {
                var root = Rect(titles[i].Replace("\n"," "),stage,186+i*262,291,250,485);
                Picture("Parchment card",root,Sprite(Art+"Karte-1.png"),0,0,250,485);
                Text("Title",root,titles[i],20,18,210,65,28);
                Picture("Stat icon",root,Sprite(Art+"Stat-Symbole/"+icons[i]+".png"),30,76,190,145).preserveAspect = true;
                Text("Description",root,descriptions[i],23,219,204,64,23);
                var card = new ShopController.Card { root = root.gameObject };
                card.level = Text("Level",root,"0 / 5",75,294,104,34,25);
                card.value = Text("Current → Next",root,"",27,333,195,48,25);
                Picture("Medallion cost icon",root,medallion,55,403,30,30).preserveAspect = true;
                card.price = Text("Cost",root,"",86,399,105,38,27,true);
                card.buy = Button("Improve",root,controller.selectedButton,22,445,206,49);
                card.action = Text("Action",card.buy.transform,"Verbessern",5,2,196,45,24);
                controller.cards[i] = card;
            }
            controller.message = Text("Purchase feedback",stage,"Dauerhafte Verbesserungen · 5 Stufen pro Stat",330,790,1012,38,24,true);
            controller.back = Button("Return to SafeZone",stage,Sprite(Art+"Button-Lang.png"),565,843,542,70);
            Text("Label",controller.back.transform,"←  Zurück zum Händlerplatz",20,8,502,54,30);
            var events = new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            controller.Refresh();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Shop.unity");
            if (!EditorBuildSettings.scenes.Any(s=>s.path=="Assets/Scenes/Shop.unity")) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene("Assets/Scenes/Shop.unity",true)}).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("SHOP_SETUP_OK");
        }
        public static void UpdateMerchant()
        {
            var shopScene = EditorSceneManager.OpenScene("Assets/Scenes/Shop.unity");
            foreach (var name in new[] { "Spieler Tab", "ATK Tab", "DEF Tab", "SPC Tab" })
            {
                var tab = GameObject.Find(name);
                if (tab != null) UnityEngine.Object.DestroyImmediate(tab);
            }
            EditorSceneManager.SaveScene(shopScene);
            var safeZone = EditorSceneManager.OpenScene("Assets/Scenes/SafeZone.unity");
            var merchant = GameObject.Find("UpgradeShop").transform;
            var trigger = GameObject.Find("UpgradeTrigger").transform;
            // Keep the interaction area grounded and independent of the billboard rotation.
            trigger.SetParent(null, true);
            trigger.position = new Vector3(2.45f, 1, 1);
            trigger.rotation = Quaternion.identity;
            trigger.localScale = Vector3.one;
            trigger.GetComponent<BoxCollider>().size = new Vector3(5, 3, 5);
            merchant.localScale = new Vector3(4,4,1);
            merchant.position = new Vector3(2.45f,2,1);
            merchant.GetComponent<MeshCollider>().enabled = false;
            var lane = UnityEngine.Object.FindFirstObjectByType<BeatLaneController>();
            lane.SetActive(false);
            var serialized = new SerializedObject(lane);
            var container = serialized.FindProperty("laneContainer").objectReferenceValue as RectTransform;
            if (container != null) container.gameObject.SetActive(false);
            EditorSceneManager.SaveScene(safeZone);
            AssetDatabase.SaveAssets();
            Capture();
            Debug.Log("MERCHANT_UPDATE_OK: no shop tabs; merchant scale 4; grounded interaction; SafeZone rhythm lane disabled");
        }
        public static void RunAndCapture() { Run(); Capture(); }
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Shop.unity");
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var controller = canvas.GetComponent<ShopController>();
            GameSession.StartNewSaveSlot(-1); GameSession.AddMusicMedallions(450); controller.Refresh();
            var rt = new RenderTexture(1672,941,24); rt.Create(); camera.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            foreach(var text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
            camera.Render(); RenderTexture.active = rt;
            var image = new Texture2D(1672,941,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1672,941),0,0); image.Apply();
            Directory.CreateDirectory("Captures"); File.WriteAllBytes("Captures/shop-preview.png",image.EncodeToPNG());
            RenderTexture.active=null; camera.targetTexture=null; rt.Release();
            UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("SHOP_CAPTURE_OK");
        }
        public static void Validate()
        {
            var backup = new SaveData(); GameSession.WriteToSaveData(backup); int slot = GameSession.SelectedSaveSlot;
            SaveSystem.EditorTestDirectory = "/tmp/rhythmancy-shop-tests-" + Guid.NewGuid().ToString("N");
            try
            {
                GameSession.StartNewSaveSlot(0);
                if (ShopUpgrades.TryBuy(0,out _) || GameSession.MusicMedallions != 0) throw new Exception("Insufficient funds check failed");
                GameSession.AddCoins(123); GameSession.AddMusicMedallions(2000);
                if (!ShopUpgrades.TryBuy(0,out _) || GameSession.MusicMedallions != 1950 || GameSession.Gold != 123) throw new Exception("Currency check failed");
                var data = SaveSystem.Load(0); GameSession.LoadFromSaveData(data);
                if (GameSession.GetCharacterBonus(CharacterStat.MaxHealth)!=20 || ShopUpgrades.Level(0)!=1) throw new Exception("Persistence failed");
                for(int i=1;i<5;i++) if(!ShopUpgrades.TryBuy(0,out _)) throw new Exception("Purchase failed");
                int balance = GameSession.MusicMedallions;
                if(ShopUpgrades.TryBuy(0,out _) || GameSession.MusicMedallions!=balance) throw new Exception("Cap failed");
                for(int i=1;i<5;i++) if(!ShopUpgrades.TryBuy(i,out _)) throw new Exception("Stat purchase failed");
                var character = new GameObject("Shop test character").AddComponent<MainCharacter>();
                if(character.Stats.maxHealth!=200 || character.Stats.auraDamage!=30 || Mathf.Abs(character.Stats.moveSpeed-3.8f)>.001f || character.Stats.maxMana!=120 || character.Stats.manaRegeneration!=6) throw new Exception("Stats failed");
                UnityEngine.Object.DestroyImmediate(character.gameObject);
                GameSession.StartNewSaveSlot(1);
                if(ShopUpgrades.Level(0)!=0 || GameSession.MusicMedallions!=0) throw new Exception("Slot isolation failed");
                Debug.Log("SHOP_TESTS_OK: currency, insufficient funds, persistence, maximum level, all five stats, slot isolation");
            }
            finally { SaveSystem.EditorTestDirectory=null; GameSession.LoadFromSaveData(backup); GameSession.SelectSaveSlot(slot); }
        }
    }
}
