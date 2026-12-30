using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Default pool of daily missions. Rewards follow the difficulty.</summary>
    public static class PrototypeMissionBuilder
    {
        private class Goal
        {
            public MissionObjectiveType Type;
            public int Target = 1;
            public string Recipe;
            public string Customer;
            public int Score;
            public QualityRating Rating = QualityRating.Poor;
            public string Unit = string.Empty;
        }

        public static DailyMissionConfig Build(List<RecipeData> recipes, IEnumerable<CustomerData> customers,
            Dictionary<string, IngredientData> ingredients, DailyEventConfig events)
        {
            var missions = new List<Object>();
            Dictionary<string, CustomerData> guests = customers.ToDictionary(item => item.Id);

            DailyMissionData Mission(MissionDifficulty difficulty, MissionCategory category, string id, string displayName,
                string description, string icon, params Goal[] goals)
            {
                var asset = PrototypeDataBuilder.LoadOrCreate<DailyMissionData>("Missions/Mission_" + id);
                Wiring.Set(asset, ("id", id), ("displayName", displayName), ("description", description),
                    ("icon", PrototypeSceneBuilder.Sprite(icon)), ("category", (int)category), ("difficulty", (int)difficulty),
                    ("isActive", true), ("isRepeatable", true), ("minimumDay", 1));
                PrototypeQualityBuilder.Fill(asset, "objectives", goals, (item, goal) =>
                {
                    item.FindPropertyRelative("type").intValue = (int)goal.Type;
                    item.FindPropertyRelative("target").intValue = goal.Target;
                    item.FindPropertyRelative("recipe").objectReferenceValue =
                        goal.Recipe != null ? recipes.Single(recipe => recipe.Id == goal.Recipe) : null;
                    item.FindPropertyRelative("customer").objectReferenceValue = goal.Customer != null ? guests[goal.Customer] : null;
                    item.FindPropertyRelative("minimumScore").intValue = goal.Score;
                    item.FindPropertyRelative("minimumRating").intValue = (int)goal.Rating;
                    item.FindPropertyRelative("upgrade").objectReferenceValue = null;
                    item.FindPropertyRelative("unit").stringValue = goal.Unit;
                });
                int money = difficulty == MissionDifficulty.Easy ? 5000 : difficulty == MissionDifficulty.Medium ? 10000 : 20000;
                int reputation = difficulty == MissionDifficulty.Easy ? 0 : difficulty == MissionDifficulty.Medium ? 1 : 3;
                SetReward(asset, money, reputation, null, 0);
                missions.Add(asset);
                return asset;
            }

            const MissionDifficulty easy = MissionDifficulty.Easy, medium = MissionDifficulty.Medium, hard = MissionDifficulty.Hard;
            Goal Orders(int count) => new Goal { Type = MissionObjectiveType.CompleteOrders, Target = count };
            Goal Sales(int amount) => new Goal { Type = MissionObjectiveType.EarnMoney, Target = amount };
            Goal Scored(int count, int score) => new Goal
            {
                Type = MissionObjectiveType.QualityOrders, Target = count, Score = score, Unit = $"đơn từ {score} điểm"
            };
            Goal Excellent(int count) => new Goal
            {
                Type = MissionObjectiveType.QualityOrders, Target = count, Rating = QualityRating.Excellent, Unit = "đơn Xuất sắc"
            };
            Goal Dish(string id, int count, int score = 0) => new Goal
            {
                Type = MissionObjectiveType.PrepareRecipe, Target = count, Recipe = id, Score = score
            };
            Goal Guest(string id, int count, int score = 0) => new Goal
            {
                Type = MissionObjectiveType.ServeCustomer, Target = count, Customer = id, Score = score
            };
            Goal Dishes(int count) => new Goal { Type = MissionObjectiveType.DifferentRecipes, Target = count };
            Goal Flawless(int count) => new Goal { Type = MissionObjectiveType.FlawlessOrders, Target = count };

            // ---- easy
            Mission(easy, MissionCategory.Service, "first_customers", "Khách mở hàng", "Phục vụ 3 khách trong ngày.",
                "Missions/mission_orders", Orders(3));
            Mission(easy, MissionCategory.Service, "steady_morning", "Buổi sáng đều tay", "Phục vụ 6 khách trong ngày.",
                "Missions/mission_orders", Orders(6));
            Mission(easy, MissionCategory.Sales, "daily_earnings", "Kiếm tiền chợ", "Bán bánh được 50.000đ.",
                "Missions/mission_money", Sales(50000));
            Mission(easy, MissionCategory.Quality, "good_start", "Bánh đầu tay", "Làm 1 ổ từ 80 điểm trở lên.",
                "Missions/mission_quality", Scored(1, 80));
            Mission(easy, MissionCategory.Recipes, "classic_taste", "Vị xưa", "Bán 1 ổ bánh mì truyền thống.",
                "Recipes/recipe_classic", Dish("classic", 1));
            Mission(easy, MissionCategory.Recipes, "spicy_day", "Cay mới đã", "Bán 1 ổ bánh mì cay.",
                "Recipes/recipe_spicy", Dish("spicy", 1));
            Mission(easy, MissionCategory.Customers, "serve_student", "Bữa sáng cho Linh", "Làm bánh cho em Linh trước giờ vô lớp.",
                "Characters/customer_student", Guest("student", 1));
            Mission(easy, MissionCategory.Customers, "serve_worker", "Chắc bụng đi làm", "Làm bánh cho anh Tuấn trước ca sáng.",
                "Characters/customer_worker", Guest("worker", 1));
            Mission(easy, MissionCategory.Customers, "serve_auntie", "Cô Ba ghé quán", "Làm bánh cho cô Ba nha.",
                "Characters/customer_auntie", Guest("auntie", 1));

            Wiring.Set(Mission(easy, MissionCategory.Service, "festival_orders", "Góp vui lễ hội",
                "Phục vụ 4 khách trong ngày lễ hội xóm.", "Events/event_neighborhood_festival", Orders(4)),
                "requiredEvent", events.Find("neighborhood_festival"));

            // ---- medium
            Mission(medium, MissionCategory.Quality, "quality_matters", "Ngon là trên hết", "Làm 3 ổ từ 80 điểm trở lên.",
                "Missions/mission_quality", Scored(3, 80));
            Mission(medium, MissionCategory.Quality, "no_complaints", "Không chê vào đâu được",
                "Làm 1 ổ không bị khách góp ý chỗ nào.", "Missions/mission_flawless", Flawless(1));
            SetReward(Mission(medium, MissionCategory.Recipes, "recipe_variety", "Đổi món", "Bán 2 món khác nhau trong ngày.",
                "Missions/mission_variety", Dishes(2)), 10000, 1, ingredients["baguette"], 3);
            Mission(medium, MissionCategory.Recipes, "grilled_pork_fans", "Thịt nướng thơm lừng", "Bán 2 ổ bánh mì thịt nướng.",
                "Recipes/recipe_grilled_pork", Dish("grilled_pork", 2));
            Mission(medium, MissionCategory.Recipes, "egg_morning", "Trứng nóng đây", "Bán 1 ổ bánh mì trứng từ 80 điểm trở lên.",
                "Recipes/recipe_egg", Dish("egg", 1, 80));
            Mission(medium, MissionCategory.Recipes, "meatball_day", "Xíu mại đậm đà", "Bán 1 ổ bánh mì xíu mại từ 80 điểm trở lên.",
                "Recipes/recipe_meatball", Dish("meatball", 1, 80));
            Mission(medium, MissionCategory.Sales, "good_sales", "Buôn may bán đắt", "Bán bánh được 90.000đ.",
                "Missions/mission_money", Sales(90000));
            Mission(medium, MissionCategory.Customers, "office_break", "Giờ nghỉ của chị Mai", "Làm cho chị Mai 1 ổ từ 80 điểm trở lên.",
                "Characters/customer_office", Guest("office", 1, 80));
            Wiring.Set(Mission(medium, MissionCategory.Business, "new_gear", "Sắm đồ cho quán", "Mua 1 món nâng cấp bất kỳ.",
                "Missions/mission_upgrade", new Goal { Type = MissionObjectiveType.PurchaseUpgrades }), "minimumDay", 3);

            // ---- hard
            Mission(hard, MissionCategory.Quality, "perfect_sandwich", "Tay nghề đầu bếp", "Làm 3 ổ được chấm Xuất sắc.",
                "Missions/mission_quality", Excellent(3));
            Mission(hard, MissionCategory.Quality, "clean_streak", "Khách khen nức nở", "Làm 2 ổ không bị khách góp ý chỗ nào.",
                "Missions/mission_flawless", Flawless(2));
            Mission(hard, MissionCategory.Service, "busy_business", "Quán đông như hội", "Phục vụ 10 khách trong ngày.",
                "Missions/mission_orders", Orders(10));
            Mission(hard, MissionCategory.Sales, "big_sales", "Ngày hốt bạc", "Bán bánh được 200.000đ.",
                "Missions/mission_money", Sales(200000));
            Mission(hard, MissionCategory.Recipes, "special_order", "Món đinh của quán", "Bán 1 ổ bánh mì đặc biệt từ 80 điểm trở lên.",
                "Recipes/recipe_special", Dish("special", 1, 80));
            Mission(hard, MissionCategory.Customers, "strict_guest", "Khách khó tính", "Làm cho anh Khoa 1 ổ từ 90 điểm trở lên.",
                "Characters/customer_reviewer", Guest("reviewer", 1, 90));
            Mission(hard, MissionCategory.Business, "rising_star", "Tiếng lành đồn xa", "Đưa quán lên cấp danh tiếng tiếp theo.",
                "Missions/mission_reputation", new Goal { Type = MissionObjectiveType.ReachReputationLevel, Target = 0 });
            Goal orders = Orders(4), sales = Sales(80000), best = Excellent(1);
            orders.Unit = "đơn";
            Mission(hard, MissionCategory.Service, "full_day", "Một ngày trọn vẹn",
                "Phục vụ 4 khách, bán được 80.000đ và có 1 ổ Xuất sắc.", "Missions/mission_combo", orders, sales, best);

            var config = PrototypeDataBuilder.LoadOrCreate<DailyMissionConfig>("Missions/DailyMissionConfig");
            Wiring.SetList(config, "missions", missions);
            return config;
        }

        private static void SetReward(DailyMissionData mission, int money, int reputation, IngredientData ingredient, int amount)
        {
            var serialized = new SerializedObject(mission);
            SerializedProperty reward = serialized.FindProperty("reward");
            reward.FindPropertyRelative("money").intValue = money;
            reward.FindPropertyRelative("reputation").intValue = reputation;
            SerializedProperty list = reward.FindPropertyRelative("ingredients");
            list.arraySize = ingredient != null ? 1 : 0;
            if (ingredient != null)
            {
                list.GetArrayElementAtIndex(0).FindPropertyRelative("ingredient").objectReferenceValue = ingredient;
                list.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = amount;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
