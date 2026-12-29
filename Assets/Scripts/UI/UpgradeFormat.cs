using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Player-facing wording of the shop upgrades.</summary>
    public static class UpgradeFormat
    {
        public static string Bonus(ShopStatBonus bonus)
        {
            string amount = bonus.amount.ToString("+0;-0");
            string percent = (bonus.amount * 100f).ToString("+0;-0") + "%";
            switch (bonus.stat)
            {
                case ShopStat.CustomersPerDay: return $"{amount} khách mỗi ngày";
                case ShopStat.StorageCapacity: return $"{amount} chỗ chứa mỗi nguyên liệu";
                case ShopStat.ToastingSpeed: return $"{percent} tốc độ nướng bánh";
                case ShopStat.GoldenTime: return $"{percent} thời gian bánh vàng giòn";
                case ShopStat.CuttingTolerance: return $"{percent} độ dễ khi thái dưa leo";
                case ShopStat.SpreadLength: return $"{percent} lượng sốt mỗi lần lấy";
                case ShopStat.CustomerPatience: return $"{percent} kiên nhẫn của khách";
                case ShopStat.CustomerAttraction: return $"{percent} sức hút khách";
                default: return string.Empty;
            }
        }

        /// <summary>Everything one level brings, one line each.</summary>
        public static string Benefits(UpgradeLevelData level)
        {
            if (level == null) return string.Empty;
            IEnumerable<string> lines = level.bonuses.Select(Bonus)
                .Concat(level.unlockedRecipes.Where(item => item != null).Select(item => "Món mới: " + item.DisplayName))
                .Concat(level.unlockedIngredients.Where(item => item != null).Select(item => "Nguyên liệu mới: " + item.DisplayName));
            return string.Join("\n", lines.Where(line => line.Length > 0));
        }

        /// <summary>Everything the bought levels bring together.</summary>
        public static string TotalBenefits(UpgradeData upgrade, int level)
        {
            var total = new List<ShopStatBonus>();
            for (int i = 1; i <= level; i++)
            {
                foreach (ShopStatBonus bonus in upgrade.GetLevel(i)?.bonuses ?? new List<ShopStatBonus>())
                {
                    int index = total.FindIndex(item => item.stat == bonus.stat);
                    if (index < 0) total.Add(bonus);
                    else total[index] = new ShopStatBonus { stat = bonus.stat, amount = total[index].amount + bonus.amount };
                }
            }
            return string.Join("\n", total.Select(Bonus));
        }

        public static string Requirement(UpgradeRequirement item)
        {
            string progress = item.IsMet ? "Xong" : $"{item.Current}/{item.Required}";
            switch (item.Type)
            {
                case UpgradeRequirementType.Reputation: return $"Đạt {item.Required} danh tiếng ({progress})";
                case UpgradeRequirementType.BusinessDay: return $"Bán tới ngày {item.Required} ({progress})";
                case UpgradeRequirementType.ShopLevel: return $"Quán cấp {item.Required} ({progress})";
                case UpgradeRequirementType.Upgrade: return $"{item.Upgrade.DisplayName} cấp {item.Required} ({progress})";
                default: return $"Có {item.Recipe.DisplayName} ({(item.IsMet ? "Xong" : "Chưa có")})";
            }
        }

        public static string Requirements(IEnumerable<UpgradeRequirement> items) =>
            string.Join("\n", items.Select(item => "· " + Requirement(item)));
    }
}
