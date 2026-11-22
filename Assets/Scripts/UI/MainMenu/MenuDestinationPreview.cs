using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RhythmWitchClone.UI.MainMenu
{
    /// <summary>Updates the shared information card without triggering navigation.</summary>
    public sealed class MenuDestinationPreview : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public TMP_Text titleTarget;
        public TMP_Text descriptionTarget;
        public Image iconTarget;
        public Sprite icon;
        public string title;
        [TextArea] public string description;
        public void Show()
        {
            if (!GetComponent<Button>().interactable) return;
            titleTarget.text = title;
            descriptionTarget.text = description;
            iconTarget.sprite = icon;
        }
        public void OnPointerEnter(PointerEventData data) => Show();
        public void OnSelect(BaseEventData data) => Show();
    }
}
