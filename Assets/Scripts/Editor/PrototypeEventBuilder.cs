using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Default events of the day and the rules for picking them.</summary>
    public static class PrototypeEventBuilder
    {
        private class Effect
        {
            public EventEffectType Type;
            public EffectOperation Operation = EffectOperation.Multiply;
            public float Value = 1f;
            public string[] Recipes = System.Array.Empty<string>();
            public RecipeCategory[] Categories = System.Array.Empty<RecipeCategory>();
            public IngredientType[] Ingredients = System.Array.Empty<IngredientType>();
            public string[] Customers = System.Array.Empty<string>();
            public int Score;
        }

        public static DailyEventConfig Build(List<RecipeData> recipes, IEnumerable<CustomerData> customers)
        {
            var events = new List<Object>();
            List<CustomerData> guests = customers.ToList();

            DailyEventData Event(DailyEventCategory category, DailyEventRarity rarity, string id, string displayName, string description,
                int days, int minimumDay, params Effect[] effects)
            {
                var asset = PrototypeDataBuilder.LoadOrCreate<DailyEventData>("Events/Event_" + id);
                Wiring.Set(asset, ("id", id), ("displayName", displayName), ("description", description), ("category", (int)category),
                    ("icon", PrototypeSceneBuilder.Sprite("Events/event_" + id)), ("rarity", (int)rarity), ("durationDays", days),
                    ("minimumDay", minimumDay), ("isActive", true), ("canRepeat", true), ("cooldownDays", 4), ("selectionWeight", 1f),
                    ("hasObjective", false));
                PrototypeQualityBuilder.Fill(asset, "effects", effects, (item, effect) =>
                {
                    item.FindPropertyRelative("type").intValue = (int)effect.Type;
                    item.FindPropertyRelative("operation").intValue = (int)effect.Operation;
                    item.FindPropertyRelative("value").floatValue = effect.Value;
                    item.FindPropertyRelative("minimumScore").intValue = effect.Score;
                    SerializedProperty target = item.FindPropertyRelative("target");
                    SetReferences(target.FindPropertyRelative("ingredients"), System.Array.Empty<Object>());
                    SetReferences(target.FindPropertyRelative("recipes"), effect.Recipes.Select(name => recipes.Single(recipe => recipe.Id == name)));
                    SetReferences(target.FindPropertyRelative("customers"), effect.Customers.Select(name => guests.Single(guest => guest.Id == name)));
                    SetNumbers(target.FindPropertyRelative("ingredientTypes"), effect.Ingredients.Select(type => (int)type));
                    SetNumbers(target.FindPropertyRelative("recipeCategories"), effect.Categories.Select(type => (int)type));
                });
                events.Add(asset);
                return asset;
            }

            void Goal(DailyEventData asset, MissionObjectiveType type, int target, int money, int reputation, string recipe = null)
            {
                Wiring.Set(asset, "hasObjective", true);
                var serialized = new SerializedObject(asset);
                SerializedProperty objective = serialized.FindProperty("objective");
                objective.FindPropertyRelative("type").intValue = (int)type;
                objective.FindPropertyRelative("target").intValue = target;
                objective.FindPropertyRelative("recipe").objectReferenceValue = recipe != null ? recipes.Single(item => item.Id == recipe) : null;
                SerializedProperty reward = serialized.FindProperty("reward");
                reward.FindPropertyRelative("money").intValue = money;
                reward.FindPropertyRelative("reputation").intValue = reputation;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            const DailyEventRarity common = DailyEventRarity.Common, uncommon = DailyEventRarity.Uncommon, rare = DailyEventRarity.Rare;
            Effect Customers(float value) => new Effect { Type = EventEffectType.CustomerSpawnRate, Value = value };
            Effect Patience(float value) => new Effect { Type = EventEffectType.CustomerPatience, Value = value };
            Effect Price(float value, params IngredientType[] types) => new Effect
            {
                Type = EventEffectType.IngredientPrice, Value = value, Ingredients = types
            };

            Event(DailyEventCategory.Business, common, "busy_street", "Phố đông người",
                "Hôm nay phố xá nhộn nhịp, khách ghé quán nhiều hơn hẳn. Nhớ chuẩn bị đủ nguyên liệu nha!", 1, 3, Customers(1.5f));
            Event(DailyEventCategory.Ingredient, common, "fresh_market", "Chợ rau tươi",
                "Rau mới về đầy chợ, giá mềm hơn mọi ngày. Tranh thủ mua trữ nha!", 1, 2,
                Price(0.8f, IngredientType.Vegetable, IngredientType.Herb));
            Event(DailyEventCategory.Customer, common, "patient_customers", "Khách thong thả",
                "Trời mát mẻ, ai cũng thong thả. Cứ từ từ làm bánh cho thật ngon.", 1, 2, Patience(1.3f));
            Goal(Event(DailyEventCategory.Recipe, common, "grilled_pork_festival", "Ngày hội thịt nướng",
                    "Mùi thịt nướng thơm lừng cả phố, ai đi ngang cũng muốn ăn!", 1, 3,
                    new Effect { Type = EventEffectType.OrderReward, Value = 1.25f, Recipes = new[] { "grilled_pork", "spicy" } },
                    new Effect { Type = EventEffectType.RecipeRequestWeight, Value = 2f, Recipes = new[] { "grilled_pork", "spicy" } }),
                MissionObjectiveType.PrepareRecipe, 2, 10000, 0, "grilled_pork");
            DailyEventData festival = Event(DailyEventCategory.Business, uncommon, "neighborhood_festival", "Lễ hội xóm",
                "Cả xóm treo đèn, mở nhạc. Khách kéo tới đông vui suốt hai ngày!", 2, 4, Customers(1.2f));
            Goal(festival, MissionObjectiveType.CompleteOrders, 8, 20000, 2);
            Event(DailyEventCategory.Business, uncommon, "community_day", "Ngày tri ân khách",
                "Quán cảm ơn bà con đã ủng hộ. Mỗi ổ bánh ngon hôm nay được nhắc tới nhiều hơn.", 1, 3,
                new Effect { Type = EventEffectType.ReputationReward, Value = 1.25f });
            Event(DailyEventCategory.Customer, rare, "food_blogger", "Blogger ẩm thực ghé phố",
                "Nghe nói anh Khoa đang đi tìm quán ngon quanh đây. Làm bánh thật khéo nha!", 1, 5,
                new Effect
                {
                    Type = EventEffectType.SpecialCustomerChance, Operation = EffectOperation.Add, Value = 0.8f, Customers = new[] { "reviewer" }
                },
                new Effect { Type = EventEffectType.ReputationReward, Value = 1.5f, Customers = new[] { "reviewer" }, Score = 80 });
            DailyEventData egg = Event(DailyEventCategory.Recipe, uncommon, "egg_day", "Ngày bánh mì trứng",
                "Sáng nay ai cũng thèm trứng ốp la béo ngậy. Nhớ mua thêm trứng nha!", 1, 3,
                new Effect { Type = EventEffectType.RecipeRequestWeight, Value = 4f, Categories = new[] { RecipeCategory.Egg } },
                new Effect { Type = EventEffectType.OrderReward, Value = 1.2f, Categories = new[] { RecipeCategory.Egg } });
            Wiring.SetList(egg, "requiredRecipes", new Object[] { recipes.Single(item => item.Id == "egg") });
            Goal(egg, MissionObjectiveType.PrepareRecipe, 2, 15000, 1, "egg");

            Event(DailyEventCategory.Customer, uncommon, "regulars_gathering", "Hội khách quen",
                "Mấy người quen rủ nhau ghé quán. Lâu ngày gặp lại, vui ghê!", 1, 4,
                new Effect { Type = EventEffectType.CustomerReturnChance, Value = 1.6f });
            Event(DailyEventCategory.Recipe, uncommon, "traditional_festival", "Hương vị xưa",
                "Bà con nhớ vị bánh mì hồi đó. Món truyền thống hôm nay được khen nhiều hơn.", 1, 4,
                new Effect { Type = EventEffectType.OrderReward, Value = 1.15f, Categories = new[] { RecipeCategory.Traditional } },
                new Effect { Type = EventEffectType.ReputationReward, Value = 1.25f, Categories = new[] { RecipeCategory.Traditional } });
            Event(DailyEventCategory.Ingredient, uncommon, "vegetable_shortage", "Khan hàng rau",
                "Mưa lớn nên rau về ít, giá nhích lên một chút. Mua vừa đủ thôi nha!", 1, 5,
                Price(1.2f, IngredientType.Vegetable, IngredientType.Herb));
            Event(DailyEventCategory.Business, uncommon, "quiet_day", "Ngày vắng khách",
                "Trời mưa lất phất, phố hơi vắng. Bù lại khách không vội, nguyên liệu cũng rẻ hơn.", 1, 5,
                Customers(0.75f), Patience(1.2f), Price(0.9f));
            Wiring.Set(Event(DailyEventCategory.Special, rare, "weekend_market", "Chợ phiên cuối tuần",
                "Cứ bảy ngày chợ phiên họp một lần. Khách thập phương ghé ăn và trả thêm cho bánh ngon!", 1, 7,
                Customers(1.25f), new Effect { Type = EventEffectType.OrderReward, Value = 1.1f }),
                ("everyDays", 7), ("priority", 10), ("cooldownDays", 0));

            var config = PrototypeDataBuilder.LoadOrCreate<DailyEventConfig>("Events/DailyEventConfig");
            Wiring.SetList(config, "events", events);
            PrototypeQualityBuilder.Fill(config, "frequency", new[] { (2, 0, 1), (5, 1, 1), (12, 1, 2) }, (item, value) =>
            {
                item.FindPropertyRelative("fromDay").intValue = value.Item1;
                item.FindPropertyRelative("minimum").intValue = value.Item2;
                item.FindPropertyRelative("maximum").intValue = value.Item3;
            });
            PrototypeQualityBuilder.Fill(config, "rarityWeights", new[] { (common, 10f), (uncommon, 6f), (rare, 3f) }, (item, value) =>
            {
                item.FindPropertyRelative("rarity").intValue = (int)value.Item1;
                item.FindPropertyRelative("weight").floatValue = value.Item2;
            });
            PrototypeQualityBuilder.Fill(config, "limits", new[]
            {
                (EventEffectType.CustomerSpawnRate, 0.5f, 2f), (EventEffectType.CustomerPatience, 0.5f, 2f),
                (EventEffectType.CustomerReturnChance, 0.25f, 3f), (EventEffectType.IngredientPrice, 0.5f, 1.5f),
                (EventEffectType.OrderReward, 1f, 1.5f), (EventEffectType.ReputationReward, 1f, 2f),
                (EventEffectType.RecipeRequestWeight, 0.1f, 6f)
            }, (item, value) =>
            {
                item.FindPropertyRelative("type").intValue = (int)value.Item1;
                item.FindPropertyRelative("minimum").floatValue = value.Item2;
                item.FindPropertyRelative("maximum").floatValue = value.Item3;
            });
            return config;
        }

        private static void SetReferences(SerializedProperty list, IEnumerable<Object> values)
        {
            Object[] items = values.ToArray();
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void SetNumbers(SerializedProperty list, IEnumerable<int> values)
        {
            int[] items = values.ToArray();
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).intValue = items[i];
        }
    }
}
