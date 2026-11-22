using System.Linq;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using RhythmWitchClone.UI;

namespace RhythmWitchClone.EditorTools
{
    public static class IllustratedMenuSetup
    {
        const string Art = "Assets/Art/Handdrawn/Menü assets/";
        static readonly Color Ink = new Color(.16f, .10f, .045f);
        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        [MenuItem("Tools/Rhythmancy/Apply Illustrated Menus")]
        public static void Run()
        {
            foreach (string asset in new[] { "Menü-Info", "Einstellungen-Button" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + asset + ".png");
                importer.spriteBorder = asset == "Menü-Info" ? new Vector4(65,65,65,65) : new Vector4(35,20,35,20);
                importer.SaveAndReimport();
            }
            foreach (string scene in new[] { "Menü", "PauseMenu" })
            {
                var loaded = EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
                var root = loaded.GetRootGameObjects().First(g => g.name == (scene == "Menü" ? "MainMenuCanvas" : "PauseMenuCanvas")).transform;
                Apply(root);
                Polish(root);
                LayoutMainMenu(root);
                foreach (var placeholder in root.GetComponentsInChildren<MenuSpritePlaceholder>(true))
                    if (placeholder.GetComponent<Button>() != null) Object.DestroyImmediate(placeholder);
                EditorSceneManager.MarkSceneDirty(loaded);
                EditorSceneManager.SaveScene(loaded);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, "Assets/Prefabs/" + root.name + ".prefab");
            }
            BuildGameOver();
            AssetDatabase.SaveAssets();
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Capture();
            Debug.Log("Illustrated menus saved successfully.");
        }
        static void Polish(Transform root)
        {
            foreach(var im in root.GetComponentsInChildren<Image>(true))
                if(im.sprite != null && (im.sprite.name == "Menü-Info" || im.sprite.name == "Einstellungen-Button")) im.type=Image.Type.Sliced;
            foreach(Transform panel in root)
            {
                if(panel.name == "MainMenuPanel")
                {
                    foreach(Transform child in panel)
                        if(child.GetComponent<Image>() != null && child.GetComponent<Button>() == null && !child.name.StartsWith("Illustrated") && child.name != "TitleIcon") child.gameObject.SetActive(false);
                    var icon=panel.Find("TitleIcon"); if(icon!=null)icon.gameObject.SetActive(false);
                }
                var heading=panel.Find("Heading"); if(heading!=null){heading.gameObject.SetActive(true);heading.SetAsLastSibling();}
                var back=panel.Find("BackButton"); if(back!=null){back.gameObject.SetActive(true);back.SetAsLastSibling();}
            }
        }
        static void LayoutMainMenu(Transform root)
        {
            var panel=root.Find("MainMenuPanel"); if(panel==null)return;
            foreach(Transform child in panel)
                if(child.GetComponent<Button>()==null) child.gameObject.SetActive(false);
            Place(panel,0,0,1660,950);
            var frame=Picture(panel,"IllustratedFrame","Menü_Rahmen",0,-25,1800,870); frame.gameObject.SetActive(true);
            var logo=Picture(panel,"IllustratedLogo","",0,365,800,290);
            logo.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/Rhythmancy-Logo.png"); logo.preserveAspect=true; logo.gameObject.SetActive(true);
            var paper=Picture(panel,"DestinationCard","Menü-Info",365,-100,870,660); paper.gameObject.SetActive(true); paper.type=Image.Type.Sliced;
            Label(paper.transform,"DestinationTitle","Spielen",100,225,570,90,52);
            Label(paper.transform,"DestinationDescription","",100,20,550,290,31);
            var body=paper.transform.Find("DestinationDescription").GetComponent<TMP_Text>(); body.alignment=TextAlignmentOptions.TopLeft;
            var infoIcon=Picture(paper.transform,"DestinationIcon","Spielstand-Symbol",-285,200,140,150); infoIcon.preserveAspect=true;
            Label(paper.transform,"MusicDecoration","♪  ♫  ♪",70,-215,620,120,95);
            string[] ids={"PlayButton","ContinueButton","SettingsButton","LoadButton","AchievementsButton","HelpButton","CreditsButton","QuitButton"};
            string[] titles={"Spielen","Fortsetzen","Einstellungen","Spielstand","Erfolge","Hilfe","Mitwirkende","Beenden"};
            string[] icons={"Spielstand-Symbol","Spielstand-Symbol","Einstellungen-Symbol","Spielstand-Symbol","Erfolge-Symbol","Hilfe-Symbol","Mitwirkende-Symbol","Beenden-Symbol"};
            string[] descriptions={
                "Wähle einen Speicherplatz und starte ein neues Spiel. Stelle dich den Notengegnern und triff die Noten im Takt!",
                "Setze dein Abenteuer mit dem zuletzt gespeicherten Spielstand fort.",
                "Passe die Lautstärke von Musik und Soundeffekten an oder ändere deine Tastenbelegung.",
                "Sieh dir deine Speicherplätze an. Lade einen gespeicherten Fortschritt oder lösche einen Spielstand.",
                "Entdecke deine freigeschalteten Erfolge und sieh, wie weit du bei den nächsten Herausforderungen bist.",
                "Lerne die Steuerung, das Rhythmussystem und deine Fähigkeiten kennen. Hier findest du die Spielanleitung.",
                "Lerne das Team hinter Rhythmancy und die Betreuung unseres Diplomarbeitsprojekts kennen.",
                "Beende Rhythmancy und kehre zum Desktop zurück. Vor dem Beenden erscheint eine Bestätigung."};
            bool hasContinue=panel.Find("ContinueButton")!=null && panel.Find("ContinueButton").gameObject.activeSelf;
            int row=0;
            for(int i=0;i<ids.Length;i++)
            {
                var t=panel.Find(ids[i]); if(t==null)continue;
                // The controller owns availability of Continue; keep its reserved compact row when present.
                if(ids[i]=="ContinueButton" && !hasContinue)continue;
                Place(t,-470,190-row++*(hasContinue?76:88),560,hasContinue?68:78);
                var im=t.GetComponent<Image>(); im.sprite=Sprite("Einstellungen-Button"); im.type=Image.Type.Sliced;
                var label=t.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
                if(label!=null){label.gameObject.SetActive(true);label.text=titles[i];label.fontSize=33;Place(label.transform,48,0,400,65);}
                var symbol=Picture(t,"DestinationSymbol",icons[i],-205,0,75,75); symbol.preserveAspect=true;
                var preview=t.GetComponent<RhythmWitchClone.UI.MainMenu.MenuDestinationPreview>()??t.gameObject.AddComponent<RhythmWitchClone.UI.MainMenu.MenuDestinationPreview>();
                preview.titleTarget=paper.transform.Find("DestinationTitle").GetComponent<TMP_Text>();preview.descriptionTarget=body;preview.iconTarget=infoIcon;
                preview.title=titles[i];preview.description=descriptions[i];preview.icon=Sprite(icons[i]);
                if(i==0)preview.Show();
            }
        }
        static void BuildGameOver()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MainMenuCanvas.prefab");
            var root=Object.Instantiate(source); root.name="IllustratedGameOver";
            Object.DestroyImmediate(root.GetComponent<RhythmWitchClone.UI.MainMenu.RhythmancyMenuController>());
            foreach(Transform child in root.transform.Cast<Transform>().ToArray())
                if(child.name!="Background" && child.name!="MainMenuPanel") Object.DestroyImmediate(child.gameObject);
            var panel=root.transform.Find("MainMenuPanel"); panel.gameObject.SetActive(true);
            foreach(Transform child in panel.Cast<Transform>().ToArray())
                if(child.GetComponent<Button>()!=null && child.name!="PlayButton" && child.name!="LoadButton" && child.name!="QuitButton") Object.DestroyImmediate(child.gameObject);
            panel.Find("IllustratedLogo").gameObject.SetActive(false);
            var banner=Picture(panel,"GameOverBanner","Einstellungen-Button",0,365,850,155); banner.type=Image.Type.Sliced;
            Label(banner.transform,"Title","Game Over",0,0,770,130,72);
            var menu=root.AddComponent<RhythmWitchClone.UI.Pause.IllustratedGameOverController>();
            menu.retryButton=panel.Find("PlayButton").GetComponent<Button>();
            menu.mainMenuButton=panel.Find("LoadButton").GetComponent<Button>();
            menu.quitButton=panel.Find("QuitButton").GetComponent<Button>();
            var buttons=new[]{menu.retryButton,menu.mainMenuButton,menu.quitButton};
            string[] titles={"Nochmal versuchen","Hauptmenü","Beenden"};
            string[] descriptions={"Starte das aktuelle Level erneut und versuche es noch einmal. Dein gespeicherter Spielstand wird dabei nicht überschrieben.","Kehre zum Hauptmenü zurück. Dort kannst du einen Spielstand laden oder ein neues Abenteuer beginnen.","Beende Rhythmancy und kehre zum Desktop zurück. Der aktuelle Versuch wird nicht gespeichert."};
            for(int i=0;i<buttons.Length;i++)
            {
                var b=buttons[i]; b.onClick=new Button.ButtonClickedEvent(); b.interactable=true;
                Place(b.transform,-470,130-i*140,560,100);
                var label=b.GetComponentsInChildren<TMP_Text>(true).First(); label.text=titles[i]; label.fontSize=30;
                var preview=b.GetComponent<RhythmWitchClone.UI.MainMenu.MenuDestinationPreview>(); preview.title=titles[i]; preview.description=descriptions[i];
                if(i==0) preview.Show();
            }
            root.GetComponent<Canvas>().sortingOrder=200;
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/IllustratedGameOver.prefab");
            Object.DestroyImmediate(root);
        }
        static void Capture()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Menü.unity");
            var canvas = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>(true)).First(c => c.name == "MainMenuCanvas");
            var camera = new GameObject("PreviewCamera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10); camera.clearFlags = CameraClearFlags.SolidColor;
            var target = new RenderTexture(1920,1080,24); camera.targetTexture=target;
            canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
            var previews=canvas.GetComponentsInChildren<RhythmWitchClone.UI.MainMenu.MenuDestinationPreview>(true).Where(p=>p.gameObject.activeSelf && p.GetComponent<Button>().interactable).ToArray();
            foreach(var preview in previews)
            {
                preview.OnPointerEnter(null);
                if(preview.titleTarget.text!=preview.title || preview.descriptionTarget.text!=preview.description || preview.iconTarget.sprite!=preview.icon)
                    throw new System.InvalidOperationException("Hover preview failed: "+preview.name);
                preview.OnSelect(null);
                if(preview.titleTarget.text!=preview.title) throw new System.InvalidOperationException("Selection preview failed: "+preview.name);
            }
            previews.First(p=>p.name=="PlayButton").Show();
            Debug.Log("PASS: main menu pointer/selection information for " + previews.Length + " buttons.");
            Directory.CreateDirectory("Captures/IllustratedMenus");
            foreach(string name in new[]{"MainMenuPanel","SettingsPanel","SaveLoadPanel","AchievementsPanel","HelpPanel","CreditsPanel","ConfirmationDialog"})
            {
                foreach(Transform child in canvas.transform)
                    if(child.name.EndsWith("Panel") || child.name=="ConfirmationDialog") child.gameObject.SetActive(child.name==name);
                Canvas.ForceUpdateCanvases();
                foreach(var rect in canvas.GetComponentsInChildren<RectTransform>()) LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active=target;
                var texture=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                texture.ReadPixels(new Rect(0,0,1920,1080),0,0); texture.Apply();
                File.WriteAllBytes("Captures/IllustratedMenus/"+name+".png",texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            }
            canvas.gameObject.SetActive(false);
            var gameOver=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/IllustratedGameOver.prefab"));
            var overCanvas=gameOver.GetComponent<Canvas>(); overCanvas.renderMode=RenderMode.ScreenSpaceCamera; overCanvas.worldCamera=camera; overCanvas.planeDistance=1;
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active=target;
            var overTexture=new Texture2D(1920,1080,TextureFormat.RGB24,false); overTexture.ReadPixels(new Rect(0,0,1920,1080),0,0); overTexture.Apply();
            File.WriteAllBytes("Captures/IllustratedMenus/GameOver.png",overTexture.EncodeToPNG()); Object.DestroyImmediate(overTexture); Object.DestroyImmediate(gameOver);
            RenderTexture.active=null; camera.targetTexture=null; Object.DestroyImmediate(target); Object.DestroyImmediate(camera.gameObject);
        }
        static void Place(Transform t, float x, float y, float w, float h)
        {
            var r = (RectTransform)t;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
        }
        static Image Picture(Transform parent, string name, string sprite, float x, float y, float w, float h)
        {
            var t = parent.Find(name);
            if (t == null) { t = new GameObject(name, typeof(RectTransform), typeof(Image)).transform; t.SetParent(parent, false); }
            var im = t.GetComponent<Image>(); im.sprite = Sprite(sprite); im.color = Color.white; im.raycastTarget = false;
            Place(t, x, y, w, h); return im;
        }
        static void Label(Transform parent, string name, string value, float x, float y, float w, float h, float size)
        {
            var t = parent.Find(name);
            if (t == null) { t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).transform; t.SetParent(parent, false); }
            var text = t.GetComponent<TMP_Text>(); text.text = value; text.font = RhythmWitchClone.UI.GameTypography.ForName(text.name);
            text.color = Ink; text.fontSize = size; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            Place(t, x, y, w, h);
        }
        static void ButtonStyle(Button button)
        {
            var im = button.GetComponent<Image>(); if (im == null) return;
            im.sprite = Sprite("Einstellungen-Button"); im.type = Image.Type.Simple; im.color = Color.white;
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .87f, .51f);
            colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.88f, .65f, .28f); colors.disabledColor = new Color(.65f, .62f, .55f); button.colors = colors;
            foreach (var text in button.GetComponentsInChildren<TMP_Text>(true)) { text.gameObject.SetActive(true); text.color = Ink; text.fontSize = 27; text.fontStyle = FontStyles.Bold; }
        }
        public static void Apply(Transform root)
        {
            if (root.Find("SettingsPanel/IllustratedTabs") != null) return;
            Picture(root, "Background", "Background", 0, 0, 1920, 1080).transform.SetAsFirstSibling();
            var decorations = root.Find("Decorations"); if (decorations != null) decorations.gameObject.SetActive(false);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) text.color = Ink;
            foreach (var button in root.GetComponentsInChildren<Button>(true)) ButtonStyle(button);
            foreach (Transform panel in root.Cast<Transform>().ToArray())
            {
                if (!panel.name.EndsWith("Panel") && panel.name != "ConfirmationDialog") continue;
                foreach (var layout in panel.GetComponents<LayoutGroup>()) Object.DestroyImmediate(layout);
                foreach (var fit in panel.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(fit);
                Place(panel, 0, 0, 1660, 950);
                var bg = panel.GetComponent<Image>(); if (bg != null) bg.color = Color.clear;
                Picture(panel, "IllustratedFrame", "Menü_Rahmen", 0, 0, 1660, 850).transform.SetAsFirstSibling();
                string title = panel.name == "SettingsPanel" ? "Einstellungen" : panel.name == "SaveLoadPanel" ? "Spielstand" : panel.name == "AchievementsPanel" ? "Erfolge" : panel.name == "HelpPanel" ? "Hilfe" : panel.name == "CreditsPanel" ? "Mitwirkende" : panel.name == "ConfirmationDialog" ? "Bestätigung" : panel.name == "NewGamePanel" ? "Neues Spiel" : panel.name == "PauseRootPanel" ? "Pause" : "Rhythmancy";
                Picture(panel, "IllustratedBanner", "Einstellungen-Button", 0, 397, 850, 125);
                Label(panel, "Heading", title, 45, 397, 690, 100, 52);
                string icon = title == "Spielstand" ? "Spielstand" : title == "Erfolge" ? "Erfolge" : title == "Hilfe" ? "Hilfe" : title == "Mitwirkende" ? "Mitwirkende" : title == "Bestätigung" ? "Beenden" : "Einstellungen";
                Picture(panel, "TitleIcon", icon + "-Symbol", -365, 400, 120, 120).preserveAspect = true;
                var back = panel.Find("BackButton"); if (back != null) Place(back, -660, -405, 290, 75);
                if (panel.name == "SettingsPanel") Settings(panel);
                else if (panel.name == "HelpPanel") Help(panel);
                else if (panel.name == "SaveLoadPanel") Saves(panel);
                else if (panel.name == "AchievementsPanel") Achievements(panel);
                else if (panel.name == "CreditsPanel")
                {
                    Paper(panel, 0, -15, 1350, 660);
                    var body = panel.Find("BodyText"); if (body != null) { Place(body, 0, -10, 1150, 580); body.GetComponent<TMP_Text>().fontSize = 32; }
                }
                else if (panel.name == "ConfirmationDialog")
                {
                    Paper(panel, 0, -20, 1250, 570);
                    var msg = panel.Find("ConfirmationMessage"); if (msg != null) { Place(msg, 0, 90, 1050, 170); msg.GetComponent<TMP_Text>().fontSize = 36; }
                    var buttons = panel.GetComponentsInChildren<Button>(true); for (int i=0;i<buttons.Length;i++) Place(buttons[i].transform, (i-(buttons.Length-1)/2f)*350, -155, 330, 85);
                }
                else
                {
                    Paper(panel, 0, -10, 870, 720);
                    var logo = panel.Find("Logo"); if (logo != null) logo.gameObject.SetActive(false);
                    foreach(var text in panel.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.transform.parent == panel && t.name != "Heading")) text.gameObject.SetActive(false);
                    var buttons = panel.GetComponentsInChildren<Button>(true); for(int i=0;i<buttons.Length;i++) Place(buttons[i].transform, 0, 265-i*78, 660, 68);
                }
            }
            Canvas.ForceUpdateCanvases();
        }
        static void Paper(Transform p,float x,float y,float w,float h) { var im=Picture(p,"IllustratedPaper","Menü-Info",x,y,w,h); im.transform.SetSiblingIndex(1); }
        static Transform Page(Transform p,string name)
        {
            var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(p,false); Place(go.transform,260,-20,960,600); return go.transform;
        }
        static void Tabs(Transform p, string[] titles, Transform[] pages)
        {
            var host=new GameObject("IllustratedTabs",typeof(RectTransform),typeof(IllustratedMenuTabs)); host.transform.SetParent(p,false); Place(host.transform,0,0,1660,950);
            var tabs=host.GetComponent<IllustratedMenuTabs>(); tabs.pages=pages.Select(t=>t.gameObject).ToArray(); tabs.buttons=new Button[titles.Length];
            for(int i=0;i<titles.Length;i++)
            {
                var im=Picture(host.transform,"Tab"+i,"Einstellungen-Button",-555,235-i*105,430,85);
                var b=im.gameObject.AddComponent<Button>(); im.raycastTarget=true; b.targetGraphic=im;
                Label(im.transform,"Label",titles[i],0,0,380,70,29); ButtonStyle(b); im.gameObject.AddComponent<MenuButtonEffect>(); tabs.buttons[i]=b;
                pages[i].gameObject.SetActive(i==0);
            }
        }
        static void Settings(Transform p)
        {
            Paper(p,260,-20,1010,690);
            var keys=Page(p,"KeyPage"); var audio=Page(p,"AudioPage");
            int k=0, a=0;
            foreach(Transform t in p.Cast<Transform>().ToArray())
            {
                if(t.name.StartsWith("Rebind_")) { t.SetParent(keys,false); Place(t,0,240-k++*54,820,47); }
                else if(t.GetComponent<Slider>() != null)
                {
                    t.SetParent(audio,false); Place(t,0,140-a*155,780,32);
                    Label(audio,"AudioLabel"+a,new[]{"Gesamtlautstärke","Musik","Soundeffekte"}[a],0,195-a*155,800,55,32); a++;
                    foreach(var im in t.GetComponentsInChildren<Image>()) im.color=im.name=="Fill" ? new Color(.85f,.52f,.12f) : new Color(.45f,.29f,.12f);
                }
                else if(t.GetComponent<TMP_Text>()!=null && t.name!="Heading") t.gameObject.SetActive(false);
            }
            var reset=p.Find("SettingsResetButton"); if(reset!=null) Place(reset,260,-405,650,70);
            Tabs(p,new[]{"Tastenbelegung","Sound"},new[]{keys,audio});
        }
        static void Help(Transform p)
        {
            Paper(p,260,-20,1010,690);
            var viewport=p.Find("HelpContentViewport"); if(viewport==null)return;
            Place(viewport,260,-20,850,560);
            var content=viewport.Find("HelpContent");
            // Keep the existing scrollable help and its dynamically updated controls text intact.
            var overview=Page(p,"OverviewPage");
            Label(overview,"Overview","Grundlagen\n\nÜberlebe die Gegnerwellen und triff die Noten im Takt.\n\nSammle Münzen, verbessere deine Fähigkeiten und nutze deine Notenblätter für Angriff, Verteidigung und Spezialangriffe.",0,0,820,530,34);
            Tabs(p,new[]{"Grundlagen","Spielanleitung"},new[]{overview,viewport});
        }
        static void Saves(Transform p)
        {
            for(int i=0;i<3;i++)
            {
                var row=p.Find("SlotRow"+i); if(row==null)continue;
                Place(row,0,210-i*195,1430,165);
                var im=row.GetComponent<Image>()??row.gameObject.AddComponent<Image>(); im.sprite=Sprite("Menü-Info"); im.color=Color.white;
                var layout=row.GetComponent<HorizontalLayoutGroup>(); if(layout!=null) { layout.padding=new RectOffset(35,35,30,30); layout.spacing=22; layout.childControlWidth=true; layout.childControlHeight=true; layout.childForceExpandWidth=false; }
                foreach(var b in row.GetComponentsInChildren<Button>()) { var le=b.GetComponent<LayoutElement>()??b.gameObject.AddComponent<LayoutElement>(); le.minWidth=190; le.preferredWidth=190; }
                foreach(var text in row.GetComponentsInChildren<TMP_Text>()) { text.fontSize=26; if(text.transform.parent==row) { var le=text.GetComponent<LayoutElement>(); if(le!=null)le.flexibleWidth=1; } }
            }
        }
        static void Achievements(Transform p)
        {
            var viewport=p.Find("AchievementListViewport"); if(viewport==null)return; Place(viewport,0,-20,1430,650);
            var list=viewport.Find("AchievementList");
            foreach(Transform row in list)
            {
                var im=row.GetComponent<Image>()??row.gameObject.AddComponent<Image>(); im.sprite=Sprite("Menü-Info"); im.color=Color.white;
                var le=row.GetComponent<LayoutElement>(); if(le!=null)le.minHeight=135;
                var layout=row.GetComponent<HorizontalLayoutGroup>(); if(layout!=null)layout.padding=new RectOffset(35,35,20,20);
                foreach(var text in row.GetComponentsInChildren<TMP_Text>())text.fontSize=29;
                var icon=row.GetComponentsInChildren<Image>().FirstOrDefault(x=>x.name.StartsWith("AchievementIcon")); if(icon!=null){icon.sprite=Sprite("Erfolge-Symbol");icon.color=Color.white;icon.preserveAspect=true;}
            }
        }
    }
}
