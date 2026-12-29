using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The panel at the top of the upgrade screen: the shop and the way to its next stage.</summary>
    public class ShopInfoUI : MonoBehaviour
    {
        [SerializeField] private Image previewImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text reputationText;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField, Tooltip("Its right anchor follows the progress.")] private RectTransform progressBar;
        [SerializeField] private TMP_Text progressText;

        public void Show(ShopUpgradeManager upgrades, ReputationManager reputation, MoneyManager money)
        {
            ShopStageData stage = upgrades.Stage;
            previewImage.sprite = stage != null ? stage.PreviewImage : null;
            previewImage.enabled = previewImage.sprite != null;
            nameText.text = stage != null ? stage.DisplayName : string.Empty;
            levelText.text = $"Quán cấp {upgrades.ShopLevel}/{upgrades.MaxShopLevel} · {upgrades.TotalUpgrades} nâng cấp";
            reputationText.text = $"{reputation.Points} danh tiếng";
            balanceText.text = MoneyFormat.Vnd(money.Balance);
            ShowProgress(upgrades, money);
        }

        private void ShowProgress(ShopUpgradeManager upgrades, MoneyManager money)
        {
            UpgradeLevelData next = upgrades.GetNextLevel(upgrades.StageUpgrade);
            float progress = 1f;
            string text = "Quán đã lên cấp cao nhất!";
            if (next != null)
            {
                // The price counts as one more condition. What was met once stays met.
                List<UpgradeRequirement> requirements = upgrades.GetRequirements(upgrades.StageUpgrade);
                bool unlocked = upgrades.IsNextLevelUnlocked(upgrades.StageUpgrade);
                float paid = next.price <= 0 ? 1f : Mathf.Clamp01(money.Balance / (float)next.price);
                progress = (requirements.Sum(item => unlocked ? 1f : item.Progress) + paid) / (requirements.Count + 1);
                text = $"Tới cấp {upgrades.ShopLevel + 1}: {Mathf.FloorToInt(progress * 100f)}%";
            }
            progressBar.anchorMax = new Vector2(progress, 1f);
            progressText.text = text;
        }
    }
}
