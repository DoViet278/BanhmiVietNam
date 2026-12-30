using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Texts about events. Effects are described from their numbers, so the text is never out of date.</summary>
    public static class EventFormat
    {
        public static string Effect(EventEffect effect)
        {
            int percent = Mathf.RoundToInt(Mathf.Abs(effect.Change) * 100f);
            bool more = effect.Change > 0f;
            string recipes = Recipes(effect.target);
            string text = effect.type switch
            {
                EventEffectType.CustomerSpawnRate => more ? $"Khách đông hơn {percent}%" : $"Khách ít hơn {percent}%",
                EventEffectType.CustomerPatience => $"{Customers(effect.target, "khách")} chờ được {(more ? "lâu hơn" : "ít hơn")} {percent}%",
                EventEffectType.CustomerReturnChance => $"{Customers(effect.target, "khách quen")} {(more ? "dễ" : "ít")} ghé lại hơn {percent}%",
                EventEffectType.IngredientPrice => $"{Ingredients(effect.target)} {(more ? "tăng" : "giảm")} giá {percent}%",
                EventEffectType.OrderReward => $"{(recipes.Length > 0 ? recipes : "mỗi đơn")}: thưởng {(more ? "+" : "-")}{percent}%",
                EventEffectType.ReputationReward => $"danh tiếng {Order(effect.target, recipes)} {(more ? "+" : "-")}{percent}%",
                EventEffectType.RecipeRequestWeight => $"khách {(more ? "hay" : "ít")} gọi {recipes} hơn",
                EventEffectType.SpecialCustomerChance => $"{Customers(effect.target, "khách đặc biệt")} dễ ghé quán",
                _ => string.Empty
            };
            if (effect.minimumScore > 0) text += $" (từ {effect.minimumScore} điểm)";
            return Capitalize(text);
        }

        public static string Effects(DailyEventData data, string separator = "\n") =>
            string.Join(separator, data.Effects.Select(item => "· " + Effect(item)));

        /// <summary>"Hôm nay", "Ngày 7–8, còn 2 ngày" or "Ngày mai".</summary>
        public static string Time(DailyEventRuntimeData item, int day)
        {
            string days = Days(item);
            switch (item.status)
            {
                case DailyEventStatus.Scheduled: return item.startDay == day + 1 ? $"Bắt đầu ngày mai ({days.ToLower()})" : days;
                case DailyEventStatus.Active: return item.endDay > item.startDay ? $"{days} · {Remaining(item, day)}" : $"{days} · chỉ hôm nay";
                default: return days;
            }
        }

        public static string Days(DailyEventRuntimeData item) =>
            item.endDay > item.startDay ? $"Ngày {item.startDay}–{item.endDay}" : $"Ngày {item.startDay}";

        public static string Remaining(DailyEventRuntimeData item, int day)
        {
            int left = item.GetDaysLeft(day);
            return left <= 1 ? "hết hôm nay" : $"còn {left} ngày";
        }

        public static string Status(DailyEventRuntimeData item) => item.status switch
        {
            DailyEventStatus.Scheduled => "Sắp tới",
            DailyEventStatus.Active => item.isCompleted ? "Đã xong mục tiêu" : "Đang diễn ra",
            DailyEventStatus.Expired => item.isCompleted ? "Đã xong mục tiêu" : "Đã kết thúc",
            DailyEventStatus.Cancelled => "Không diễn ra",
            _ => string.Empty
        };

        /// <summary>"3/8 đơn đã xong · Thưởng 20.000đ"</summary>
        public static string Objective(DailyEventData data, DailyEventRuntimeData item)
        {
            string progress = MissionFormat.Progress(data.Objective, item.objective.current, item.objective.target);
            string reward = MissionFormat.Reward(data.Reward);
            return reward.Length == 0 ? progress : $"{progress} · {(item.isRewardGranted ? "Đã nhận" : "Thưởng")} {reward}";
        }

        private static string Order(EventTarget target, string recipes)
        {
            if (target.HasCustomers) return "từ đơn của " + Customers(target, string.Empty);
            return recipes.Length > 0 ? "từ " + recipes : "mỗi đơn ngon";
        }

        private static string Customers(EventTarget target, string everybody) =>
            target.HasCustomers ? Join(target.customers.Select(item => item.DisplayName)) : everybody;

        private static string Recipes(EventTarget target) => Join(target.recipes.Select(RecipeFormat.Inline)
            .Concat(target.recipeCategories.Select(item => item switch
            {
                RecipeCategory.Traditional => "món truyền thống",
                RecipeCategory.Meat => "món thịt",
                RecipeCategory.Egg => "món trứng",
                _ => "món đặc biệt"
            })));

        private static string Ingredients(EventTarget target) => !target.HasIngredients ? "mọi nguyên liệu"
            : Join(target.ingredients.Select(item => item.InlineName).Concat(target.ingredientTypes.Select(item => item switch
            {
                IngredientType.Bread => "bánh mì",
                IngredientType.Spread => "đồ phết",
                IngredientType.Protein => "thịt, chả, trứng",
                IngredientType.Vegetable => "rau củ",
                IngredientType.Herb => "rau thơm",
                _ => "gia vị"
            })));

        private static string Join(IEnumerable<string> names)
        {
            string[] parts = names.ToArray();
            return parts.Length < 2 ? string.Concat(parts) : $"{string.Join(", ", parts.Take(parts.Length - 1))} và {parts[parts.Length - 1]}";
        }

        private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text.Substring(1);
    }
}
