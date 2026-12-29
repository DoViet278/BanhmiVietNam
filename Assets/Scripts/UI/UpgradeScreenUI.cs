using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// The upgrade screen: the shop on top, one tab per category, and a card for every upgrade or stage.
    /// All rules are in <see cref="ShopUpgradeManager"/>; this class only asks and shows.
    /// </summary>
    public class UpgradeScreenUI : MonoBehaviour
    {
        private static readonly Color Good = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        private static readonly Color Bad = new Color32(0xC6, 0x2F, 0x2A, 0xFF);
        private static readonly Color Neutral = new Color32(0x5B, 0x2D, 0x18, 0xFF);

        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private ReputationManager reputation;
        [SerializeField] private MoneyManager money;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private ConfirmDialogUI confirm;
        [SerializeField] private UpgradeSuccessUI success;
        [SerializeField] private ToastUI toast;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private ShopInfoUI info;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private UpgradeItemUI itemPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField, Tooltip("In the order of UpgradeCategory.")] private Button[] tabs = Array.Empty<Button>();
        [SerializeField] private Color activeTabColor = new Color32(0xE8, 0x75, 0x2A, 0xFF);
        [SerializeField] private Color otherTabColor = new Color32(0xC9, 0x9A, 0x6B, 0xFF);

        private readonly List<UpgradeItemUI> items = new List<UpgradeItemUI>();
        private UpgradeCategory category;

        private void Awake()
        {
            root.SetActive(false);
            foreach (UpgradeData upgrade in upgrades.Upgrades)
            {
                if (upgrade != null && upgrade != upgrades.StageUpgrade) AddCard(upgrade, 0);
            }
            for (int level = 1; level <= upgrades.MaxShopLevel; level++) AddCard(upgrades.StageUpgrade, level);
            for (int i = 0; i < tabs.Length; i++)
            {
                var target = (UpgradeCategory)i;
                tabs[i].onClick.AddListener(() => ShowCategory(target));
            }
        }

        private void AddCard(UpgradeData upgrade, int stageLevel)
        {
            UpgradeItemUI item = Instantiate(itemPrefab, scroll.content);
            item.Setup(upgrade, stageLevel);
            item.BuyRequested += HandleBuyRequested;
            items.Add(item);
        }

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            upgrades.Changed += Refresh;
            money.BalanceChanged += HandleBalanceChanged;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            upgrades.Changed -= Refresh;
            money.BalanceChanged -= HandleBalanceChanged;
        }

        public void Open()
        {
            interaction.SetPaused(this, true);
            root.SetActive(true);
            ShowCategory(category);
            StartCoroutine(UITween.Pop(window, 0.85f, 0.2f));
        }

        private void Close()
        {
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void ShowCategory(UpgradeCategory target)
        {
            category = target;
            Refresh();
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
        }

        private void HandleBalanceChanged(int balance) => Refresh();

        private void Refresh()
        {
            if (!root.activeSelf) return;
            info.Show(upgrades, reputation, money);
            for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == (int)category ? activeTabColor : otherTabColor;
            foreach (UpgradeItemUI item in items)
            {
                UpgradeCategory own = item.StageLevel > 0 ? UpgradeCategory.Expansion : item.Upgrade.Category;
                item.gameObject.SetActive(own == category);
                if (own == category) item.Show(item.StageLevel > 0 ? DescribeStage(item.StageLevel) : DescribeUpgrade(item.Upgrade));
            }
        }

        // ---- contents of the cards

        private UpgradeCardContent DescribeUpgrade(UpgradeData upgrade)
        {
            int level = upgrades.GetLevel(upgrade);
            var content = new UpgradeCardContent
            {
                Icon = upgrade.Icon, Title = upgrade.DisplayName, Level = $"Cấp {level}/{upgrade.MaxLevel}",
                Description = upgrade.Description,
                Benefits = level < upgrade.MaxLevel
                    ? UpgradeFormat.Benefits(upgrade.GetLevel(level + 1)) : UpgradeFormat.TotalBenefits(upgrade, level)
            };
            DescribeOffer(upgrade, ref content);
            return content;
        }

        private UpgradeCardContent DescribeStage(int level)
        {
            ShopStageData stage = upgrades.GetStage(level);
            int current = upgrades.ShopLevel;
            var content = new UpgradeCardContent
            {
                Icon = stage.PreviewImage, Title = stage.DisplayName, Level = "Cấp " + level, Description = stage.Description,
                Benefits = level > 1 ? UpgradeFormat.Benefits(upgrades.StageUpgrade.GetLevel(level - 1)) : string.Join("\n", stage.Features),
                Highlighted = level == current, StatusColor = Good
            };
            if (level == current + 1) DescribeOffer(upgrades.StageUpgrade, ref content);
            else if (level == current) content.Status = "Quán của bạn đang ở đây";
            else if (level < current) content.Status = "Đã đạt được";
            else
            {
                content.Status = $"Cần lên cấp {level - 1} trước";
                content.StatusColor = Neutral;
                content.Locked = true;
            }
            return content;
        }

        private void DescribeOffer(UpgradeData upgrade, ref UpgradeCardContent content)
        {
            UpgradeStatus status = upgrades.GetStatus(upgrade);
            int price = upgrades.GetNextLevel(upgrade)?.price ?? 0;
            content.Button = MoneyFormat.Vnd(price);
            content.StatusColor = Good;
            switch (status)
            {
                case UpgradeStatus.Available:
                    content.Status = "Nâng cấp được rồi!";
                    content.CanBuy = true;
                    break;
                case UpgradeStatus.NotEnoughMoney:
                    content.Status = $"Đã mở khóa\nCòn thiếu {MoneyFormat.Vnd(price - money.Balance)}";
                    content.StatusColor = Bad;
                    // Stays clickable, so the player gets an explanation.
                    content.CanBuy = true;
                    break;
                case UpgradeStatus.RequirementsNotMet:
                    content.Status = UpgradeFormat.Requirements(upgrades.GetRequirements(upgrade));
                    content.StatusColor = Neutral;
                    content.Locked = true;
                    break;
                case UpgradeStatus.MaxLevel:
                    content.Status = "Đã đạt cấp tối đa";
                    content.Button = string.Empty;
                    break;
                default:
                    content.Status = "Sắp ra mắt";
                    content.StatusColor = Neutral;
                    content.Button = string.Empty;
                    content.Locked = true;
                    break;
            }
        }

        // ---- buying

        private void HandleBuyRequested(UpgradeData upgrade)
        {
            UpgradeStatus status = upgrades.GetStatus(upgrade);
            UpgradeLevelData next = upgrades.GetNextLevel(upgrade);
            if (status == UpgradeStatus.NotEnoughMoney)
            {
                toast.ShowWarning($"Không đủ tiền! Bạn còn thiếu {MoneyFormat.Vnd(next.price - money.Balance)}");
                return;
            }
            if (status != UpgradeStatus.Available) return;

            int level = upgrades.GetLevel(upgrade) + 1;
            confirm.Show("Nâng cấp quán?", $"{DisplayName(upgrade, level)}\n{UpgradeFormat.Benefits(next)}\n\nGiá: {MoneyFormat.Vnd(next.price)}\n" +
                $"Tiền còn lại: {MoneyFormat.Vnd(money.Balance - next.price)}", "Nâng cấp", () => Buy(upgrade, level));
        }

        private string DisplayName(UpgradeData upgrade, int level) =>
            upgrade == upgrades.StageUpgrade ? upgrades.GetStage(level + 1).DisplayName : $"{upgrade.DisplayName} cấp {level}";

        private void Buy(UpgradeData upgrade, int level)
        {
            if (!upgrades.TryPurchase(upgrade, level))
            {
                toast.ShowWarning("Chưa nâng cấp được, tiền của bạn vẫn còn nguyên");
                return;
            }
            string benefits = UpgradeFormat.Benefits(upgrade.GetLevel(level));
            if (upgrade == upgrades.StageUpgrade)
            {
                ShopStageData stage = upgrades.Stage;
                success.Show("Quán đã lên đời!", stage.PreviewImage, stage.DisplayName, $"Quán cấp {upgrades.ShopLevel}",
                    string.Join("\n", stage.Features) + "\n" + benefits);
            }
            else success.Show("Nâng cấp thành công!", upgrade.PreviewImage, upgrade.DisplayName, $"Cấp {level}/{upgrade.MaxLevel}", benefits);
        }
    }
}
