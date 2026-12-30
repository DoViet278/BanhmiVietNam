using System.Collections.Generic;
using System.Text;

namespace BanhMi
{
    /// <summary>Texts about missions that more than one screen needs.</summary>
    public static class MissionFormat
    {
        public static string Difficulty(MissionDifficulty difficulty) => difficulty switch
        {
            MissionDifficulty.Easy => "Dễ",
            MissionDifficulty.Medium => "Vừa",
            _ => "Khó"
        };

        /// <summary>E.g. "2/3 đơn đã xong". Several objectives are separated by dots.</summary>
        public static string Progress(DailyMissionData data, DailyMissionRuntimeData mission)
        {
            var text = new StringBuilder();
            for (int i = 0; i < data.Objectives.Count; i++)
            {
                MissionObjective objective = data.Objectives[i];
                // A completed mission stays readable, even when its objectives were changed since.
                int target = i < mission.objectives.Count ? mission.objectives[i].target : objective.target;
                int current = mission.isCompleted ? target : mission.objectives[i].current;
                if (text.Length > 0) text.Append(" · ");
                text.Append(Progress(objective, current, target));
            }
            return text.ToString();
        }

        public static string Progress(MissionObjective objective, int current, int target)
        {
            bool isMoney = objective.type == MissionObjectiveType.EarnMoney;
            string numbers = isMoney ? $"{MoneyFormat.Vnd(current)}/{MoneyFormat.Vnd(target)}" : $"{current}/{target}";
            string unit = string.IsNullOrEmpty(objective.unit) ? Unit(objective.type) : objective.unit;
            return unit.Length > 0 ? $"{numbers} {unit}" : numbers;
        }

        /// <summary>For a sentence, e.g. "10.000đ, 1 danh tiếng và 3 bánh mì".</summary>
        public static string Reward(MissionReward reward)
        {
            var parts = new List<string>();
            if (reward.money > 0) parts.Add(MoneyFormat.Vnd(reward.money));
            if (reward.reputation > 0) parts.Add($"{reward.reputation} danh tiếng");
            foreach (IngredientReward item in reward.ingredients)
            {
                if (item.ingredient != null) parts.Add($"{item.amount} {item.ingredient.InlineName}");
            }
            if (parts.Count < 2) return string.Concat(parts);
            string last = parts[parts.Count - 1];
            parts.RemoveAt(parts.Count - 1);
            return $"{string.Join(", ", parts)} và {last}";
        }

        private static string Unit(MissionObjectiveType type) => type switch
        {
            MissionObjectiveType.CompleteOrders => "đơn đã xong",
            MissionObjectiveType.EarnMoney => "tiền bán",
            MissionObjectiveType.QualityOrders => "đơn đạt yêu cầu",
            MissionObjectiveType.PrepareRecipe => "ổ đã làm",
            MissionObjectiveType.DifferentRecipes => "món khác nhau",
            MissionObjectiveType.ServeCustomer => "lượt khách",
            MissionObjectiveType.FlawlessOrders => "đơn không lỗi",
            MissionObjectiveType.ReachReputationLevel => "điểm danh tiếng",
            MissionObjectiveType.PurchaseUpgrades => "món nâng cấp",
            _ => string.Empty
        };
    }
}
