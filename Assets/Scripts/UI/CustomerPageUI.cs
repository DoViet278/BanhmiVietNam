using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The page of one customer in the customer book. Only shows what the player has found out.</summary>
    public class CustomerPageUI : MonoBehaviour
    {
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text characterText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RelationshipBarUI relationship;
        [SerializeField] private TMP_Text nextBenefitText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text statsText2;
        [SerializeField, Tooltip("The first one is the favourite recipe, the others are ingredients.")] private CustomerTasteUI[] tastes;
        [SerializeField] private TMP_Text lastVisitText;
        [SerializeField] private TMP_Text benefitsText;

        /// <param name="lastRecipe">What they had on the last finished visit, or null.</param>
        public void Show(CustomerData customer, CustomerRuntimeData record, RegularCustomerConfig config, RecipeData lastRecipe)
        {
            CustomerProfileData profile = customer.Profile;
            portrait.sprite = customer.HappySprite;
            nameText.text = customer.DisplayName;
            characterText.text = $"{CustomerFormat.Name(profile.Category)} · {CustomerFormat.Name(profile.Personality)}";
            descriptionText.text = profile.Description;

            int level = config.GetLevelFor(record.points);
            RelationshipLevelData next = config.GetLevel(level + 1);
            levelText.text = config.GetLevel(level).displayName;
            relationship.Show(config, record.points);
            nextBenefitText.text = next != null ? $"{next.displayName}: {next.benefit}" : config.GetLevel(level).description;

            statsText.text = $"Số lần ghé: {record.totalVisits}\nĐơn hoàn thành: {record.completedOrders}\nĐơn hài lòng: {record.satisfiedOrders}";
            statsText2.text = $"Đã chi: {MoneyFormat.Vnd(record.moneySpent)}\nGặp lần đầu: ngày {record.firstVisitDay}\nGhé gần nhất: ngày {record.lastVisitDay}";
            ShowTastes(profile, record, config);
            lastVisitText.text = DescribeLastVisit(record.LastResult, lastRecipe);
            benefitsText.text = DescribeBenefits(config, record);
        }

        private void ShowTastes(CustomerProfileData profile, CustomerRuntimeData record, RegularCustomerConfig config)
        {
            if (!string.IsNullOrEmpty(record.favoriteRecipeId) && profile.FavoriteRecipe != null)
            {
                tastes[0].Show(profile.FavoriteRecipe.Icon, "Món ruột: " + RecipeFormat.Inline(profile.FavoriteRecipe));
            }
            else
            {
                int left = Mathf.Max(1, config.OrdersUntilFavoriteIsKnown - record.completedOrders);
                tastes[0].Show(null, $"Món ruột: {CustomerFormat.Unknown} (bán thêm {left} ổ)");
            }
            IReadOnlyList<IngredientPreference> all = profile.IngredientPreferences;
            for (int i = 1; i < tastes.Length; i++)
            {
                if (i > all.Count) tastes[i].Hide();
                else if (record.Knows(all[i - 1])) tastes[i].Show(all[i - 1].ingredient.Icon, CustomerFormat.Taste(all[i - 1]));
                else tastes[i].Show(null, $"{CustomerFormat.Unknown} (thân hơn sẽ kể)");
            }
        }

        private static string DescribeLastVisit(CustomerVisitRecord visit, RecipeData recipe)
        {
            if (visit == null) return "Chưa có đơn nào hoàn thành.";
            string points = $"tình thân {CustomerFormat.Signed(visit.points)}";
            if (visit.score < 0) return $"Lần trước: về tay không, {points}";
            string dish = recipe != null ? RecipeFormat.Inline(recipe) : "bánh mì";
            return $"Lần trước: {dish}, {visit.score} điểm, {points}";
        }

        private static string DescribeBenefits(RegularCustomerConfig config, CustomerRuntimeData record)
        {
            var builder = new StringBuilder();
            for (int level = 2; level <= config.Levels.Count; level++)
            {
                if (builder.Length > 0) builder.Append('\n');
                RelationshipLevelData data = config.GetLevel(level);
                bool open = record.claimedLevels.Contains(level);
                builder.Append(open ? "<color=#3E8E41>" : "<color=#9A7B62>").Append("· ").Append(data.displayName).Append(": ").Append(data.benefit)
                    .Append(open ? " (đã mở)" : string.Empty).Append("</color>");
            }
            return builder.ToString();
        }
    }
}
