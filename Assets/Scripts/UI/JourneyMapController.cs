using RhythmWitchClone.Core;
using RhythmWitchClone.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RhythmWitchClone.UI
{
    public sealed class JourneyMapController : MonoBehaviour
    {
        public Button[] stages;
        public TMP_Text[] statuses;
        public TMP_Text detail, wallet;
        public Button shopButton, merchantButton;
        public GameObject shopPanelPrefab;
        public CanvasGroup mapGroup;
        ShopController shop;
        void Start()
        {
            JourneyProgress.EnsureManager();
            LevelManager.Instance?.RestoreContext(-1,-1);
            Time.timeScale = 1; Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            for(int i=0;i<stages.Length;i++) { int index=i; stages[i].onClick.AddListener(()=>EnterStage(index)); }
            shopButton.onClick.AddListener(OpenShop); merchantButton.onClick.AddListener(OpenShop);
            Refresh();
            if (!JourneyProgress.SaveMap(out string error)) detail.text = "Speichern fehlgeschlagen: " + error;
            if (JourneyProgress.OpenShopOnArrival) { JourneyProgress.OpenShopOnArrival=false; OpenShop(); }
        }
        public void Refresh()
        {
            int next=0;
            for(int i=0;i<stages.Length;i++)
            {
                bool done=JourneyProgress.Completed(i), unlocked=JourneyProgress.Unlocked(i);
                stages[i].interactable=unlocked;
                stages[i].image.color=unlocked ? new Color(1,1,1,0) : new Color(.08f,.04f,.12f,.58f);
                statuses[i].text=done ? "Geschafft • erneut spielen" : unlocked ? (i==0 ? "Tutorial starten" : "Stage starten") : "Noch gesperrt";
                if(done) next=i+1;
            }
            detail.text=next>=5 ? "Alle 5 Stages geschafft – jede Stage ist erneut spielbar." : $"Stage {next+1} · {JourneyProgress.Names[next]} · Abschluss: {100+next*50} Medaillons";
            wallet.text=$"{GameSession.MusicMedallions} Musik-Medaillons";
        }
        public void EnterStage(int index)
        {
            if (!JourneyProgress.Unlocked(index)) return;
            if (!JourneyProgress.SaveMap(out string error)) { detail.text="Speichern fehlgeschlagen: "+error; return; }
            JourneyProgress.EnsureManager();
            LevelManager.Instance.LoadJourneyStage(index);
        }
        public void OpenShop()
        {
            if (shop == null)
            {
                shop=Instantiate(shopPanelPrefab).GetComponent<ShopController>();
                shop.embeddedPanel=true;
                shop.closed=()=> { mapGroup.interactable=true; mapGroup.blocksRaycasts=true; Refresh(); shopButton.Select(); };
            }
            mapGroup.interactable=false; mapGroup.blocksRaycasts=false;
            shop.gameObject.SetActive(true); shop.Refresh();
        }
    }
}
