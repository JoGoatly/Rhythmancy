using RhythmWitchClone.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RhythmWitchClone.Levels
{
    public sealed class JourneyStage : MonoBehaviour
    {
        void Awake() { JourneyProgress.EnsureManager(); }
        void Start()
        {
            var canvas = new GameObject("Return to travel map",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder=20;
            var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1672,941);
            var rect=new GameObject("Zur Reisekarte",typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<RectTransform>();
            rect.SetParent(canvas.transform,false); rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(1,1); rect.anchoredPosition=new Vector2(-24,-24); rect.sizeDelta=new Vector2(235,50);
            rect.GetComponent<Image>().color=new Color(.18f,.1f,.2f,.94f);
            rect.GetComponent<Button>().onClick.AddListener(JourneyProgress.ReturnToMap);
            var label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); label.transform.SetParent(rect,false);
            label.rectTransform.anchorMin=Vector2.zero; label.rectTransform.anchorMax=Vector2.one; label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.text="← Reisekarte"; label.font=GameTypography.Body; label.fontSize=26; label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
        }
    }
}
