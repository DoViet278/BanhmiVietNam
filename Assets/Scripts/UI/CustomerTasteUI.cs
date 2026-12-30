using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One thing a customer likes or avoids, or a question mark while it is unknown.</summary>
    public class CustomerTasteUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text label;

        public void Show(Sprite icon, string text)
        {
            gameObject.SetActive(true);
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
            label.text = text;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
