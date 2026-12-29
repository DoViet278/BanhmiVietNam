using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Everything a card shows.</summary>
    public struct UpgradeCardContent
    {
        public Sprite Icon;
        public string Title;
        public string Level;
        public string Description;
        public string Benefits;
        public string Status;
        public Color StatusColor;
        /// <summary>Empty = no button.</summary>
        public string Button;
        public bool CanBuy;
        public bool Locked;
        /// <summary>The stage the player is in.</summary>
        public bool Highlighted;
    }

    /// <summary>One card of the upgrade screen: an upgrade or a stage of the shop.</summary>
    public class UpgradeItemUI : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text benefitsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyLabel;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highlightColor = new Color32(0xE6, 0xF5, 0xD8, 0xFF);

        public UpgradeData Upgrade { get; private set; }
        /// <summary>Counts from 1. 0 for a normal upgrade.</summary>
        public int StageLevel { get; private set; }

        public event Action<UpgradeData> BuyRequested;

        private void Awake() => buyButton.onClick.AddListener(HandleBuy);

        private void OnDestroy() => buyButton.onClick.RemoveListener(HandleBuy);

        public void Setup(UpgradeData upgrade, int stageLevel = 0)
        {
            Upgrade = upgrade;
            StageLevel = stageLevel;
            name = stageLevel > 0 ? $"Stage_{stageLevel}" : $"Upgrade_{upgrade.Id}";
        }

        public void Show(UpgradeCardContent content)
        {
            iconImage.sprite = content.Icon;
            iconImage.enabled = content.Icon != null;
            nameText.text = content.Title;
            levelText.text = content.Level;
            descriptionText.text = content.Description;
            benefitsText.text = content.Benefits;
            statusText.text = content.Status;
            statusText.color = content.StatusColor;
            lockIcon.SetActive(content.Locked);
            background.color = content.Highlighted ? highlightColor : normalColor;
            buyButton.gameObject.SetActive(!string.IsNullOrEmpty(content.Button));
            buyButton.interactable = content.CanBuy;
            buyLabel.text = content.Button;
        }

        private void HandleBuy() => BuyRequested?.Invoke(Upgrade);
    }
}
