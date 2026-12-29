using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace BanhMi.EditorTools
{
    /// <summary>Default recipes and what each of them asks for.</summary>
    public static class PrototypeRecipeBuilder
    {
        public static List<RecipeData> Build(Dictionary<string, IngredientData> ingredients)
        {
            RecipeData Recipe(string id, string displayName, int price, RecipeDifficulty difficulty, RecipeCategory category,
                int seconds, string line, string description, params (string id, int quantity)[] content)
            {
                var asset = PrototypeDataBuilder.LoadOrCreate<RecipeData>("Recipes/Recipe_" + id);
                var picture = PrototypeSceneBuilder.Sprite("Recipes/recipe_" + id);
                Wiring.Set(asset, ("id", id), ("displayName", displayName), ("description", description), ("orderLine", line),
                    ("icon", picture), ("previewImage", picture), ("difficulty", (int)difficulty), ("category", (int)category),
                    ("estimatedSeconds", seconds), ("sellPrice", price));
                PrototypeQualityBuilder.Fill(asset, "ingredients", content, (item, value) =>
                {
                    item.FindPropertyRelative("ingredient").objectReferenceValue = ingredients[value.id];
                    item.FindPropertyRelative("quantity").intValue = value.quantity;
                });
                PrototypeQualityBuilder.Fill(asset, "preparationSteps",
                    BuildSteps(content.Select(item => (ingredients[item.id], item.quantity)).ToList()),
                    (item, text) => item.stringValue = text);
                return asset;
            }

            var classic = Recipe("classic", "Bánh mì truyền thống", 25000, RecipeDifficulty.Easy, RecipeCategory.Traditional, 45,
                "Cho một ổ bánh mì truyền thống nha!", "Bơ, pate, chả lụa và dưa leo. Hương vị ai cũng quen.",
                ("butter", 1), ("pate", 1), ("cha_lua", 3), ("cucumber_slice", 4), ("coriander", 2));
            var pork = Recipe("grilled_pork", "Bánh mì thịt nướng", 32000, RecipeDifficulty.Easy, RecipeCategory.Meat, 45,
                "Đói quá! Cho một ổ gấp đôi thịt nướng nha.", "Thịt nướng thơm lừng, ăn cùng đồ chua giòn giòn.",
                ("pork", 4), ("pickles", 3), ("coriander", 2), ("mayonnaise", 1));
            var spicy = Recipe("spicy", "Bánh mì cay", 28000, RecipeDifficulty.Easy, RecipeCategory.Meat, 45,
                "Làm một ổ thật cay nha, càng cay càng ngon!", "Dành cho người mê ớt. Nhớ chuẩn bị nước uống!",
                ("pate", 1), ("pork", 3), ("pickles", 2), ("chili", 3));
            var coldCuts = Recipe("cold_cuts", "Bánh mì thịt nguội", 34000, RecipeDifficulty.Medium, RecipeCategory.Traditional, 55,
                "Cho một ổ thịt nguội đầy đủ nha!", "Chả lụa xếp dày, thêm bơ, pate, đồ chua và chút ớt.",
                ("butter", 1), ("pate", 1), ("cha_lua", 4), ("pickles", 3), ("coriander", 2), ("chili", 1));
            var egg = Recipe("egg", "Bánh mì trứng", 33000, RecipeDifficulty.Medium, RecipeCategory.Egg, 50,
                "Cho một ổ bánh mì trứng ốp la nha!", "Trứng ốp la béo ngậy, món sáng nhanh gọn.",
                ("butter", 1), ("egg", 2), ("cucumber_slice", 4), ("coriander", 2), ("mayonnaise", 1));
            var meatball = Recipe("meatball", "Bánh mì xíu mại", 38000, RecipeDifficulty.Medium, RecipeCategory.Meat, 50,
                "Nghe nói quán có xíu mại, cho một ổ nha!", "Xíu mại mềm, đậm đà, nóng hổi.",
                ("pate", 1), ("meatball", 3), ("pickles", 3), ("coriander", 2), ("chili", 1));
            var chicken = Recipe("chicken", "Bánh mì gà", 40000, RecipeDifficulty.Medium, RecipeCategory.Meat, 55,
                "Cho một ổ bánh mì gà thật nhiều gà nha!", "Gà áp chảo vàng ươm, sốt béo và rau thơm.",
                ("butter", 1), ("chicken", 4), ("pickles", 2), ("coriander", 2), ("mayonnaise", 1));
            var special = Recipe("special", "Bánh mì đặc biệt", 55000, RecipeDifficulty.Hard, RecipeCategory.Special, 75,
                "Cho một ổ đặc biệt, bỏ hết mọi thứ ngon vô nha!", "Món tủ của quán: thịt, chả, trứng, đủ cả!",
                ("butter", 1), ("pate", 1), ("pork", 2), ("cha_lua", 3), ("egg", 1), ("cucumber_slice", 3), ("pickles", 2),
                ("coriander", 2), ("chili", 1));

            Unlock(coldCuts, RecipeUnlockConditions.Reputation, reputation: 50);
            Unlock(egg, RecipeUnlockConditions.CompletedOrders, orders: 10);
            Unlock(meatball, RecipeUnlockConditions.BusinessDay, day: 3);
            Unlock(chicken, RecipeUnlockConditions.Reputation, reputation: 150);
            Unlock(special, RecipeUnlockConditions.Reputation | RecipeUnlockConditions.PreviousRecipes, 300, 1, 0,
                coldCuts, egg, chicken);
            return new List<RecipeData> { classic, pork, spicy, coldCuts, egg, meatball, chicken, special };
        }

        private static void Unlock(RecipeData recipe, RecipeUnlockConditions conditions, int reputation = 0, int day = 1,
            int orders = 0, params RecipeData[] previous)
        {
            var asset = PrototypeDataBuilder.LoadOrCreate<RecipeUnlockData>("Recipes/Unlock_" + recipe.Id);
            Wiring.Set(asset, ("conditions", (int)conditions), ("requiredReputation", reputation), ("requiredDay", day),
                ("requiredCompletedOrders", orders));
            Wiring.SetList(asset, "requiredRecipes", previous);
            Wiring.Set(recipe, "unlock", asset);
        }

        /// <summary>Instructions in the order in which the kitchen works.</summary>
        private static List<string> BuildSteps(IReadOnlyList<(IngredientData ingredient, int quantity)> content)
        {
            string Names(IngredientHandling handling) => string.Join(" và ",
                content.Where(item => item.ingredient.Handling == handling).Select(item => item.ingredient.InlineName));

            var steps = new List<string> { "Nướng bánh mì đến khi vàng giòn." };
            string spreads = Names(IngredientHandling.SpreadWithKnife);
            if (spreads.Length > 0) steps.Add($"Phết {spreads} đều khắp mặt bánh.");
            if (content.Any(item => item.ingredient.Id == "cucumber_slice")) steps.Add("Cắt dưa leo thành lát đều nhau.");
            steps.Add("Xếp nhân: " + string.Join(", ", content.Where(item => !item.ingredient.IsSpread)
                .Select(item => $"{item.quantity} {item.ingredient.InlineName}")) + ".");
            string sauce = Names(IngredientHandling.Squeeze);
            if (sauce.Length > 0) steps.Add($"Xịt {sauce} lên trên.");
            steps.Add("Giao bánh cho khách khi còn nóng.");
            return steps;
        }
    }
}
