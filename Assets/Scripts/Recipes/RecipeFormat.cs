using System.Collections.Generic;
using System.Text;

namespace BanhMi
{
    /// <summary>Player-facing wording that the recipe displays share.</summary>
    public static class RecipeFormat
    {
        public static string Name(RecipeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case RecipeDifficulty.Easy: return "Dễ";
                case RecipeDifficulty.Medium: return "Vừa";
                default: return "Khó";
            }
        }

        public static string Name(RecipeCategory category)
        {
            switch (category)
            {
                case RecipeCategory.Traditional: return "Truyền thống";
                case RecipeCategory.Meat: return "Món thịt";
                case RecipeCategory.Egg: return "Món trứng";
                default: return "Đặc biệt";
            }
        }

        /// <summary>The name for use inside a sentence, where Vietnamese writes it in lower case.</summary>
        public static string Inline(RecipeData recipe) =>
            string.IsNullOrEmpty(recipe.DisplayName) ? string.Empty : char.ToLowerInvariant(recipe.DisplayName[0]) + recipe.DisplayName.Substring(1);

        public static string Requirement(RecipeRequirement item)
        {
            switch (item.Condition)
            {
                case RecipeUnlockConditions.Reputation: return $"Đạt {item.Required} danh tiếng";
                case RecipeUnlockConditions.BusinessDay: return $"Bán tới ngày {item.Required}";
                case RecipeUnlockConditions.CompletedOrders: return $"Phục vụ {item.Required} đơn hàng";
                case RecipeUnlockConditions.ShopLevel: return $"Quán đạt cấp {item.Required}";
                case RecipeUnlockConditions.Money: return $"Có {MoneyFormat.Vnd(item.Required)} trong tay";
                default: return $"Mở {item.Recipe.DisplayName}";
            }
        }

        /// <summary>"7/10", or whether another recipe is there already.</summary>
        public static string Progress(RecipeRequirement item)
        {
            if (item.IsMet) return "Xong";
            if (item.Condition == RecipeUnlockConditions.PreviousRecipes) return "Chưa có";
            return item.Condition == RecipeUnlockConditions.Money
                ? $"{MoneyFormat.Vnd(item.Current)}/{MoneyFormat.Vnd(item.Required)}" : $"{item.Current}/{item.Required}";
        }

        /// <summary>One line per requirement.</summary>
        public static string Requirements(IReadOnlyList<RecipeRequirement> items)
        {
            // An unlock without conditions is waiting for an upgrade.
            if (items.Count == 0) return "Mở khi nâng cấp quán";
            var builder = new StringBuilder();
            foreach (RecipeRequirement item in items)
            {
                if (builder.Length > 0) builder.Append('\n');
                builder.Append("· ").Append(Requirement(item)).Append(" (").Append(Progress(item)).Append(')');
            }
            return builder.ToString();
        }

        public static string Steps(IReadOnlyList<string> steps)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < steps.Count; i++)
            {
                if (i > 0) builder.Append('\n');
                builder.Append(i + 1).Append(". ").Append(steps[i]);
            }
            return builder.ToString();
        }

        /// <summary>Spreads are judged by how they cover the bread, so they have no number.</summary>
        public static string Quantity(RecipeIngredient item) => item.ingredient.IsSpread ? "phết đều" : "x" + item.quantity;
    }
}
