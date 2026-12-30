using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace BanhMi.EditorTools
{
    /// <summary>Default data of the regular customers: who they are, what they like and how friendships grow.</summary>
    public static class PrototypeCustomerBuilder
    {
        private struct Profile
        {
            public string Description;
            public CustomerCategory Category;
            public CustomerPersonality Personality;
            public string[] Recipes;
            public float RecipeChance;
            public (string id, PreferenceKind kind, int amount)[] Tastes;
            public float Generosity;
            public int EarliestDay, MinimumDays, MaximumDays;
            public float ReturnChance;
            public string Introduction;
            public string[] Greetings, Praises, Complaints;
            public string Usual;
        }

        private struct Level
        {
            public string Name, Description, Benefit;
            public int Points, Preferences, Money, Reputation;
            public float Tip, Return;
        }

        private static readonly Dictionary<string, Profile> Profiles = new Dictionary<string, Profile>
        {
            ["student"] = new Profile
            {
                Description = "Học sinh trường gần quán. Sáng nào cũng vội, mà bụng đói là không chịu được.",
                Category = CustomerCategory.Student, Personality = CustomerPersonality.Cheerful,
                Recipes = new[] { "egg", "classic" }, RecipeChance = 0.65f, Generosity = 0.7f,
                Tastes = new[] { ("cucumber_slice", PreferenceKind.Extra, 1), ("mayonnaise", PreferenceKind.Extra, 1), ("chili", PreferenceKind.Without, 1) },
                EarliestDay = 1, MinimumDays = 1, MaximumDays = 3, ReturnChance = 0.65f,
                Introduction = "Dạ chào quán, em mới tới lần đầu!",
                Greetings = new[] { "Em lại ghé nè!", "Chào quán, em Linh nè!" },
                Praises = new[] { "Bữa trước ngon ghê, em ghé nữa nè!", "Bánh lần trước ngon xỉu luôn!" },
                Complaints = new[] { "Lần này quán làm kỹ giúp em nha." },
                Usual = "Cho em {0} như mọi khi nha!"
            },
            ["worker"] = new Profile
            {
                Description = "Thợ sửa xe đầu ngõ. Làm việc nặng nên thích ổ bánh thật chắc bụng.",
                Category = CustomerCategory.Worker, Personality = CustomerPersonality.Hurried,
                Recipes = new[] { "grilled_pork", "meatball" }, RecipeChance = 0.7f, Generosity = 1f,
                Tastes = new[] { ("pickles", PreferenceKind.Extra, 2), ("chili", PreferenceKind.Extra, 1), ("coriander", PreferenceKind.Less, 1) },
                EarliestDay = 1, MinimumDays = 1, MaximumDays = 2, ReturnChance = 0.7f,
                Introduction = "Quán mới mở hả? Để thử coi.",
                Greetings = new[] { "Chào chủ quán!", "Làm lẹ giúp anh nha!" },
                Praises = new[] { "Bữa trước ăn no tới chiều luôn!", "Bánh ở đây được đó!" },
                Complaints = new[] { "Bữa trước chưa đã, nay ráng nha." },
                Usual = "Như cũ nha chủ quán, {0}!"
            },
            ["auntie"] = new Profile
            {
                Description = "Hàng xóm sát vách, người chỉ bạn nghề làm bánh. Ăn cay giỏi nhất xóm.",
                Category = CustomerCategory.LocalResident, Personality = CustomerPersonality.Friendly,
                Recipes = new[] { "spicy", "cold_cuts" }, RecipeChance = 0.6f, Generosity = 1f,
                Tastes = new[] { ("chili", PreferenceKind.Extra, 2), ("pate", PreferenceKind.Extra, 1), ("mayonnaise", PreferenceKind.Without, 1) },
                EarliestDay = 1, MinimumDays = 1, MaximumDays = 3, ReturnChance = 0.6f,
                Introduction = "Cô ghé mở hàng cho con nè!",
                Greetings = new[] { "Cô lại ghé nè con!", "Nay buôn bán sao rồi con?" },
                Praises = new[] { "Bữa trước ngon lắm con!", "Cô khen con với cả xóm rồi đó!" },
                Complaints = new[] { "Làm từ từ thôi con, cô đợi được." },
                Usual = "Cho cô {0} như mọi bữa nghen con!"
            },
            ["uncle"] = new Profile
            {
                Description = "Thầy giáo về hưu, kén ăn có tiếng. Hợp ý rồi thì sẽ ghé hoài.",
                Category = CustomerCategory.LocalResident, Personality = CustomerPersonality.Picky,
                Recipes = new[] { "meatball", "classic" }, RecipeChance = 0.75f, Generosity = 1.2f,
                Tastes = new[] { ("coriander", PreferenceKind.Without, 1), ("chili", PreferenceKind.Less, 1), ("pate", PreferenceKind.Extra, 1) },
                EarliestDay = 2, MinimumDays = 2, MaximumDays = 4, ReturnChance = 0.5f,
                Introduction = "Nghe nói quán làm khéo, để chú thử.",
                Greetings = new[] { "Chú ghé đây con.", "Vẫn bán ở đây hả con?" },
                Praises = new[] { "Bữa trước hợp ý chú đó.", "Con làm bánh có nghề lắm." },
                Complaints = new[] { "Chú cho con thêm cơ hội nữa đó." },
                Usual = "Món cũ nha con, {0}."
            },
            ["office"] = new Profile
            {
                Description = "Làm việc ở tòa nhà bên kia đường. Giờ nghỉ ngắn nên quý ai làm nhanh gọn.",
                Category = CustomerCategory.OfficeWorker, Personality = CustomerPersonality.Hurried,
                Recipes = new[] { "chicken", "grilled_pork" }, RecipeChance = 0.65f, Generosity = 1.3f,
                Tastes = new[] { ("cucumber_slice", PreferenceKind.Extra, 1), ("chili", PreferenceKind.Without, 1), ("pickles", PreferenceKind.Less, 1) },
                EarliestDay = 1, MinimumDays = 1, MaximumDays = 4, ReturnChance = 0.5f,
                Introduction = "Chị nghe đồng nghiệp chỉ tới đây.",
                Greetings = new[] { "Chị lại tới nè em!", "Chào em, chị tranh thủ giờ nghỉ." },
                Praises = new[] { "Bữa trước ngon, chị nhớ hoài!", "Cả phòng chị khen quán đó!" },
                Complaints = new[] { "Lần này làm kỹ giúp chị nha." },
                Usual = "Cho chị {0} như mọi khi nha em!"
            },
            ["reviewer"] = new Profile
            {
                Description = "Chuyên đi ăn thử rồi kể cho cả ngàn người nghe. Mê những ổ bánh nhiều hương vị.",
                Category = CustomerCategory.FoodLover, Personality = CustomerPersonality.Curious,
                Recipes = new[] { "special", "cold_cuts" }, RecipeChance = 0.5f, Generosity = 1.5f,
                Tastes = new[] { ("pickles", PreferenceKind.Extra, 1), ("coriander", PreferenceKind.Extra, 1), ("butter", PreferenceKind.Extra, 1) },
                EarliestDay = 1, MinimumDays = 2, MaximumDays = 5, ReturnChance = 0.45f,
                Introduction = "Quán này đang nổi, mình tới quay thử!",
                Greetings = new[] { "Mình quay lại nữa nè!", "Nay có gì mới không quán?" },
                Praises = new[] { "Tập trước nhiều người khen quán lắm!", "Bữa trước ngon nên mình quay lại!" },
                Complaints = new[] { "Mong hôm nay khá hơn bữa trước." },
                Usual = "Cho mình {0}, món ruột của mình!"
            }
        };

        public static RegularCustomerConfig Build(List<CustomerData> regulars, List<CustomerData> passersby, List<RecipeData> recipes,
            Dictionary<string, IngredientData> ingredients)
        {
            foreach (CustomerData customer in regulars)
            {
                Wiring.Set(customer, "profile", BuildProfile(customer.Id, Profiles[customer.Id], recipes, ingredients));
            }
            var config = PrototypeDataBuilder.LoadOrCreate<RegularCustomerConfig>("Customers/RegularCustomerConfig");
            Wiring.SetList(config, "regulars", regulars);
            Wiring.SetList(config, "passersby", passersby);
            PrototypeQualityBuilder.Fill(config, "levels", new[]
            {
                new Level { Name = "Khách Lạ", Description = "Mới gặp vài lần, chưa biết nhiều về nhau.", Benefit = "Bắt đầu làm quen" },
                new Level
                {
                    Name = "Quen Mặt", Points = 20, Description = "Gặp là nhận ra liền.", Preferences = 1,
                    Benefit = "Kể một sở thích"
                },
                new Level
                {
                    Name = "Quen Tên", Points = 50, Description = "Ghé quán là hỏi thăm nhau vài câu.", Preferences = 1, Tip = 0.04f,
                    Benefit = "Kể thêm sở thích, gửi thêm tiền khi hài lòng"
                },
                new Level
                {
                    Name = "Khách Quen", Points = 100, Description = "Nghĩ tới bánh mì là nghĩ tới quán.", Preferences = 1, Tip = 0.06f,
                    Return = 0.15f, Money = 15000, Benefit = "Ghé thường hơn, tặng 15.000đ"
                },
                new Level
                {
                    Name = "Khách Ruột", Points = 200, Description = "Coi quán như người nhà.", Tip = 0.1f, Return = 0.25f, Money = 30000,
                    Reputation = 5, Benefit = "Tặng 30.000đ và 5 danh tiếng"
                }
            }, (item, level) =>
            {
                item.FindPropertyRelative("displayName").stringValue = level.Name;
                item.FindPropertyRelative("requiredPoints").intValue = level.Points;
                item.FindPropertyRelative("description").stringValue = level.Description;
                item.FindPropertyRelative("benefit").stringValue = level.Benefit;
                item.FindPropertyRelative("tipShare").floatValue = level.Tip;
                item.FindPropertyRelative("returnChanceBonus").floatValue = level.Return;
                item.FindPropertyRelative("revealedPreferences").intValue = level.Preferences;
                SerializedProperty reward = item.FindPropertyRelative("reward");
                reward.FindPropertyRelative("money").intValue = level.Money;
                reward.FindPropertyRelative("reputation").intValue = level.Reputation;
                reward.FindPropertyRelative("ingredients").arraySize = 0;
            });
            PrototypeQualityBuilder.Fill(config, "ratingChanges", new[]
            {
                (QualityRating.Excellent, 10), (QualityRating.Good, 6), (QualityRating.Average, 2), (QualityRating.Poor, -5)
            }, (item, value) =>
            {
                item.FindPropertyRelative("rating").intValue = (int)value.Item1;
                item.FindPropertyRelative("change").intValue = value.Item2;
            });
            return config;
        }

        private static CustomerProfileData BuildProfile(string id, Profile data, List<RecipeData> recipes,
            Dictionary<string, IngredientData> ingredients)
        {
            var asset = PrototypeDataBuilder.LoadOrCreate<CustomerProfileData>("Customers/Profile_" + id);
            Wiring.Set(asset, ("description", data.Description), ("category", (int)data.Category), ("personality", (int)data.Personality),
                ("preferredRecipeChance", data.RecipeChance), ("generosity", data.Generosity), ("earliestDay", data.EarliestDay),
                ("minimumDaysBetweenVisits", data.MinimumDays), ("maximumDaysBetweenVisits", data.MaximumDays),
                ("returnChance", data.ReturnChance), ("introduction", data.Introduction), ("usualOrder", data.Usual));
            Wiring.SetList(asset, "preferredRecipes", data.Recipes.Select(recipe => recipes.Single(item => item.Id == recipe)));
            PrototypeQualityBuilder.Fill(asset, "ingredientPreferences", data.Tastes, (item, taste) =>
            {
                item.FindPropertyRelative("ingredient").objectReferenceValue = ingredients[taste.id];
                item.FindPropertyRelative("kind").intValue = (int)taste.kind;
                item.FindPropertyRelative("amount").intValue = taste.amount;
            });
            void Lines(string field, string[] lines) => PrototypeQualityBuilder.Fill(asset, field, lines, (item, line) => item.stringValue = line);
            Lines("greetings", data.Greetings);
            Lines("praises", data.Praises);
            Lines("complaints", data.Complaints);
            return asset;
        }
    }
}
