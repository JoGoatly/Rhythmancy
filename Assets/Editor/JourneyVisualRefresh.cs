using System.IO;
using RhythmWitchClone.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    public static class JourneyVisualRefresh
    {
        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/Menü assets/"+name+".png");
        static void Place(RectTransform r,float x,float y,float w,float h)
        { r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h); }
        static Image Picture(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {
            var existing=parent.Find(name); var image=existing!=null ? existing.GetComponent<Image>() : new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false); Place(image.rectTransform,x,y,w,h); image.sprite=sprite; image.color=Color.white; image.raycastTarget=false; return image;
        }
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Reisekarte.unity");
            var controller=Object.FindFirstObjectByType<JourneyMapController>(); var root=controller.transform.Find("Map layout");
            var background=root.Find("Backdrop").GetComponent<Image>(); background.sprite=Load("Background"); background.color=Color.white;
            var frame=Picture(root,"Musical map frame",Load("Menü_Rahmen"),435,15,802,911); frame.transform.SetSiblingIndex(1);
            var map=(RectTransform)root.Find("Travel map"); Place(map,465,43,805,917); map.localScale=Vector3.one*.922f; frame.transform.SetSiblingIndex(map.GetSiblingIndex()+1);
            foreach(string name in new[]{"Subtitle","Hint","Shop hint"}) { var item=root.Find(name); if(item!=null) item.gameObject.SetActive(false); }
            var title=root.Find("Title").GetComponent<TMP_Text>(); Place(title.rectTransform,660,12,350,55); title.fontSize=38; title.color=new Color(.18f,.12f,.09f); title.text="Deine Reise";
            var titlePlate=Picture(root,"Title parchment",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/Shop-Sprites/Button-Lang.png"),645,8,380,62);
            titlePlate.transform.SetAsLastSibling(); title.transform.SetAsLastSibling();
            // Compact captions sit on the frame instead of occupying the landscape at either side.
            Place(controller.detail.rectTransform,480,895,725,38); controller.detail.fontSize=20; controller.detail.enableAutoSizing=true; controller.detail.fontSizeMin=14; controller.detail.fontSizeMax=20; controller.detail.color=new Color(1,.93f,.77f);
            var progressPlate=Picture(root,"Progress backing",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/Shop-Sprites/Button-Dunkel.png"),480,896,725,38);
            progressPlate.transform.SetAsLastSibling(); controller.detail.transform.SetAsLastSibling();
            Place(controller.wallet.rectTransform,497,846,350,42); controller.wallet.fontSize=23; controller.wallet.color=new Color(.16f,.1f,.08f);
            var walletPlate=Picture(root,"Wallet parchment",AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Handdrawn/Shop-Sprites/Button-Lang.png"),487,840,370,54);
            walletPlate.transform.SetAsLastSibling(); controller.wallet.transform.SetAsLastSibling();
            Place((RectTransform)controller.shopButton.transform,880,834,310,66);
            var label=controller.shopButton.GetComponentInChildren<TMP_Text>(); Place(label.rectTransform,0,8,310,50); label.fontSize=29; label.text="Zum Shop";
            controller.shopButton.transform.SetAsLastSibling();
            EditorSceneManager.SaveScene(scene);
            var panel=PrefabUtility.LoadPrefabContents("Assets/Prefabs/ShopPanel.prefab");
            try
            {
                var stage=panel.transform.Find("Shop • 16:9");
                var bg=Picture(stage,"Enchanted forest",Load("Background"),0,0,1672,941); bg.transform.SetAsFirstSibling();
                var shade=stage.Find("Twilight"); if(shade!=null) shade.GetComponent<Image>().color=Color.clear;
                PrefabUtility.SaveAsPrefabAsset(panel,"Assets/Prefabs/ShopPanel.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(panel); }
            var shopScene=EditorSceneManager.OpenScene("Assets/Scenes/Shop.unity");
            var shop=Object.FindFirstObjectByType<ShopController>(); var shopRoot=shop.transform.Find("Shop • 16:9");
            Picture(shopRoot,"Enchanted forest",Load("Background"),0,0,1672,941).transform.SetAsFirstSibling();
            shopRoot.Find("Twilight").GetComponent<Image>().color=Color.clear;
            EditorSceneManager.SaveScene(shopScene); AssetDatabase.SaveAssets();
            JourneyMapSetup.Capture(); CapturePanel(); Debug.Log("JOURNEY_VISUAL_REFRESH_OK");
        }
        static void CapturePanel()
        {
            var canvas=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShopPanel.prefab")).GetComponent<Canvas>();
            canvas.GetComponent<ShopController>().Refresh();
            var camera=Object.FindFirstObjectByType<Camera>(); var rt=new RenderTexture(1672,941,24); rt.Create(); camera.targetTexture=rt;
            canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases(); foreach(var text in canvas.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
            camera.Render(); RenderTexture.active=rt;
            var image=new Texture2D(1672,941,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1672,941),0,0); image.Apply();
            File.WriteAllBytes("Captures/shop-panel.png",image.EncodeToPNG());
            RenderTexture.active=null; camera.targetTexture=null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(image);
        }
    }
}
