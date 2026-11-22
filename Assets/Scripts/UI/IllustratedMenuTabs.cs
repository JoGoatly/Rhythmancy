using UnityEngine;
using UnityEngine.UI;

namespace RhythmWitchClone.UI
{
    public sealed class IllustratedMenuTabs : MonoBehaviour
    {
        public Button[] buttons;
        public GameObject[] pages;
        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => Select(index));
            }
        }
        private void OnEnable() => Select(0);
        public void Select(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                buttons[i].GetComponent<Image>().color = i == index ? new Color(1f, .82f, .42f) : Color.white;
            }
        }
    }
}
