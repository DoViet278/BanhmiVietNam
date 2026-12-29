using System.Text;

namespace BanhMi
{
    /// <summary>Player-facing wording that several reputation displays share.</summary>
    public static class ReputationFormat
    {
        public static string Signed(int amount) => amount > 0 ? "+" + amount : amount.ToString();

        /// <summary>"120/150", or only the points once there is nothing left to reach.</summary>
        public static string Progress(int points, ReputationLevelData next) =>
            next != null ? $"{points}/{next.requiredPoints}" : $"{points} điểm";

        /// <summary>One entry per line: money first, then what is unlocked.</summary>
        public static string Rewards(ReputationLevelData level, string separator)
        {
            var builder = new StringBuilder();
            void Append(string text)
            {
                if (builder.Length > 0) builder.Append(separator);
                builder.Append(text);
            }
            if (level.moneyReward > 0) Append("Tiền thưởng " + MoneyFormat.Vnd(level.moneyReward));
            foreach (ReputationUnlock unlock in level.unlocks)
            {
                Append(unlock.available ? unlock.displayName : unlock.displayName + " (sắp ra mắt)");
            }
            return builder.ToString();
        }

        public static string Attraction(ReputationLevelData level)
        {
            int percent = UnityEngine.Mathf.RoundToInt((level.customerMultiplier - 1f) * 100f);
            return percent > 0 ? $"Khách ghé nhiều hơn {percent}%" : string.Empty;
        }
    }
}
