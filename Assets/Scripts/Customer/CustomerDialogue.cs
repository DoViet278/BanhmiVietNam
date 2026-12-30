using System.Collections.Generic;
using System.Linq;

namespace BanhMi
{
    /// <summary>
    /// What a customer with a profile says at the counter. Every line follows from the record and the order,
    /// so nobody claims something that did not happen.
    /// </summary>
    public static class CustomerDialogue
    {
        /// <param name="record">May be null for a stranger.</param>
        /// <param name="priorVisits">Without the current one.</param>
        public static string GetOrderLine(OrderData order, CustomerRuntimeData record, int priorVisits)
        {
            CustomerProfileData profile = order.Customer.Profile;
            // The line of the recipe praises everything in it, so it would contradict a wish.
            string wanted = order.Requests.Count == 0 ? order.Recipe.OrderLine
                : $"Cho một ổ {RecipeFormat.Inline(order.Recipe)}, nhớ {DescribeRequests(order.Requests)} nha!";
            if (record == null || priorVisits <= 0) return Join(profile.Introduction, wanted);
            if (order.Recipe == profile.FavoriteRecipe && record.favoriteOrders > 0 && !string.IsNullOrEmpty(profile.UsualOrder))
            {
                string usual = string.Format(profile.UsualOrder, RecipeFormat.Inline(order.Recipe));
                return order.Requests.Count == 0 ? usual : $"{usual} Nhớ {DescribeRequests(order.Requests)} nha!";
            }
            return Join(GetGreeting(profile, record, priorVisits), wanted);
        }

        /// <summary>"thêm ớt, khỏi bỏ ngò rí"</summary>
        public static string DescribeRequests(IReadOnlyList<IngredientPreference> requests) =>
            string.Join(", ", requests.Select(CustomerFormat.Wish));

        private static string GetGreeting(CustomerProfileData profile, CustomerRuntimeData record, int priorVisits)
        {
            CustomerVisitRecord last = record.LastResult;
            if (last != null && !last.satisfied && IsBad(last)) return Pick(profile.Complaints, priorVisits);
            // Now and then a plain greeting, so the praise does not wear out.
            if (last != null && last.satisfied && priorVisits % 2 == 1) return Pick(profile.Praises, priorVisits / 2);
            return Pick(profile.Greetings, priorVisits / 2);
        }

        /// <summary>Sent away, or the relationship suffered.</summary>
        private static bool IsBad(CustomerVisitRecord visit) => visit.score < 0 || visit.points < 0;

        private static string Pick(IReadOnlyList<string> lines, int turn) => lines.Count == 0 ? null : lines[turn % lines.Count];

        private static string Join(string first, string second) =>
            string.IsNullOrEmpty(first) ? second : string.IsNullOrEmpty(second) ? first : first + " " + second;
    }
}
