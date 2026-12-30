namespace BanhMi
{
    /// <summary>Player-facing wording that the customer displays share.</summary>
    public static class CustomerFormat
    {
        /// <summary>Stands for everything the player has not found out yet.</summary>
        public const string Unknown = "???";

        public static string Name(CustomerCategory category)
        {
            switch (category)
            {
                case CustomerCategory.Student: return "Học sinh";
                case CustomerCategory.Worker: return "Người lao động";
                case CustomerCategory.OfficeWorker: return "Dân văn phòng";
                case CustomerCategory.FoodLover: return "Người sành ăn";
                default: return "Hàng xóm";
            }
        }

        public static string Name(CustomerPersonality personality)
        {
            switch (personality)
            {
                case CustomerPersonality.Cheerful: return "Vui vẻ";
                case CustomerPersonality.Hurried: return "Hay vội";
                case CustomerPersonality.Curious: return "Thích khám phá";
                case CustomerPersonality.Picky: return "Kén ăn";
                default: return "Thân thiện";
            }
        }

        /// <summary>For use inside a sentence of the customer: "thêm ớt".</summary>
        public static string Wish(IngredientPreference preference)
        {
            switch (preference.kind)
            {
                case PreferenceKind.Extra: return "thêm " + preference.ingredient.InlineName;
                case PreferenceKind.Less: return "bớt " + preference.ingredient.InlineName;
                default: return "khỏi bỏ " + preference.ingredient.InlineName;
            }
        }

        /// <summary>For the customer book: "Thích nhiều ớt".</summary>
        public static string Taste(IngredientPreference preference)
        {
            switch (preference.kind)
            {
                case PreferenceKind.Extra: return "Thích thêm " + preference.ingredient.InlineName;
                case PreferenceKind.Less: return "Ăn ít " + preference.ingredient.InlineName;
                default: return "Không ăn " + preference.ingredient.InlineName;
            }
        }

        public static string Signed(int points) => points > 0 ? "+" + points : points.ToString();
    }
}
