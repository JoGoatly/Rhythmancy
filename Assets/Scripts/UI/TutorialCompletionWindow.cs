using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RhythmWitchClone.UI
{
    /// <summary>Resolution-independent tutorial celebration using the game's illustrated menu art.</summary>
    public static class TutorialCompletionWindow
    {
        public static void Show(UnityAction continueToNextZone)
        {
            var root = new GameObject("TutorialCompletion", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var shade = Picture(root.transform, "Backdrop", Vector2.zero, Vector2.zero, null);
            shade.color = new Color(.08f, .12f, .08f, .56f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;

            var paper = Picture(root.transform, "Parchment", Vector2.zero, new Vector2(760, 500),
                Resources.Load<Sprite>("TutorialCompletion/Parchment"));
            Label(paper.transform, "Eyebrow", "TUTORIAL ABGESCHLOSSEN", 155, 26, new Color(.35f, .40f, .22f));
            Label(paper.transform, "Heading", "Super!", 75, 76, new Color(.22f, .29f, .14f));
            Label(paper.transform, "Message", "Du hast das Tutorial geschafft.", -5, 34, new Color(.24f, .18f, .12f));
            Label(paper.transform, "Encouragement", "Dein Abenteuer geht weiter!", -62, 25, new Color(.38f, .32f, .22f));

            var buttonImage = Picture(paper.transform, "ContinueButton", new Vector2(0, -155),
                new Vector2(540, 88), Resources.Load<Sprite>("TutorialCompletion/Button"));
            buttonImage.raycastTarget = true;
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            var colors = button.colors;
            colors.normalColor = new Color(.85f, .94f, .73f);
            colors.highlightedColor = new Color(.96f, 1f, .86f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.67f, .79f, .54f);
            button.colors = colors;
            var caption = Label(button.transform, "Caption", "Zur Reisekarte & zum Shop", 0, 32, new Color(.19f, .25f, .12f));
            caption.rectTransform.sizeDelta = new Vector2(480, 70);
            button.onClick.AddListener(() =>
            {
                button.interactable = false;
                continueToNextZone();
            });
            button.Select();
        }

        private static Image Picture(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, string value, float y, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = new Vector2(650, 100);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.font = name == "Heading" ? GameTypography.Heading : GameTypography.Body;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }
    }
}
