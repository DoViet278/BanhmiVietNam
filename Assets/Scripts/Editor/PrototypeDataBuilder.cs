using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BanhMi.EditorTools
{
    /// <summary>Creates the font and the ScriptableObject data used by the prototype.</summary>
    public static class PrototypeDataBuilder
    {
        private const string DataRoot = "Assets/ScriptableObjects/";
        private const string FontSource = "Assets/Art/UI/Fonts/Roboto-Bold.ttf";
        private const string FontAsset = "Assets/Art/UI/Fonts/Roboto-Bold SDF.asset";

        public class PrototypeData
        {
            public IngredientCatalog Catalog;
            public List<RecipeData> Recipes;
            public RegularCustomerConfig Customers;
            public ToastSettings Toast;
            public CuttingSettings Cutting;
            public BusinessSettings Business;
            public StoryData Story;
            public ProgressionData Progression;
            public QualityEvaluationConfig Quality;
            public QualityFeedbackData QualityTexts;
            public RewardConfig Rewards;
            public ReputationConfig Reputation;
            public DailyMissionConfig Missions;
            public DailyEventConfig Events;
        }

        public static PrototypeData Build()
        {
            Dictionary<string, IngredientData> ingredients = BuildIngredients();

            var catalog = LoadOrCreate<IngredientCatalog>("Ingredients/IngredientCatalog");
            Wiring.Set(catalog, "defaultBread", ingredients["baguette"]);
            Wiring.SetList(catalog, "ingredients", 
                ingredients.Values.Where(item => ingredients.Values.All(other => other.PreparedForm != item)));

            List<RecipeData> recipes = PrototypeRecipeBuilder.Build(ingredients);

            var customers = new List<CustomerData>
            {
                Customer("student", "Linh", "Ngon quá! Em cảm ơn ạ!", 1f),
                Customer("worker", "Anh Tuấn", "Đúng vị rồi. Cảm ơn chủ quán!", 0.9f),
                Customer("auntie", "Cô Ba", "Ngon quá! Mai cô lại ghé nha.", 1.2f),
                Customer("uncle", "Chú Tư", "Chà, vừa miệng chú rồi đó!", 1f)
            };

            // These two only come once the stall is known well enough.
            CustomerData office = Customer("office", "Chị Mai", "Ngon đó em, cảm ơn nha!", 0.9f);
            CustomerData reviewer = Customer("reviewer", "Anh Khoa", "Ngon! Mình sẽ giới thiệu quán.", 1.1f, 2f);

            var passersby = new List<CustomerData>
            {
                Customer("market", "Cô Đi Chợ", "Ngon hết sẩy!", 1f),
                Customer("rider", "Anh Giao Hàng", "Quá đã!", 0.9f),
                Customer("tourist", "Khách Du Lịch", "Tuyệt vời!", 1.1f)
            };
            List<CustomerData> regulars = customers.Concat(new[] { office, reviewer }).ToList();
            RegularCustomerConfig people = PrototypeCustomerBuilder.Build(regulars, passersby, recipes, ingredients);

            ProgressionData progression = BuildProgression(recipes);
            var story = LoadOrCreate<StoryData>("Story/Story_introduction");
            PrototypeStoryBuilder.Fill(story, customers[2], customers[0]);

            DailyEventConfig events = PrototypeEventBuilder.Build(recipes, regulars);
            AssetDatabase.SaveAssets();
            return new PrototypeData
            {
                Events = events,
                Catalog = catalog, Recipes = recipes, Customers = people,
                Toast = LoadOrCreate<ToastSettings>("Settings/ToastSettings"),
                Cutting = LoadOrCreate<CuttingSettings>("Settings/CuttingSettings"),
                Business = LoadOrCreate<BusinessSettings>("Settings/BusinessSettings"),
                Story = story,
                Progression = progression,
                Quality = PrototypeQualityBuilder.BuildConfig(ingredients),
                QualityTexts = PrototypeQualityBuilder.BuildFeedback(),
                Rewards = PrototypeQualityBuilder.BuildRewards(),
                Reputation = PrototypeReputationBuilder.Build(office, reviewer),
                Missions = PrototypeMissionBuilder.Build(recipes, regulars, ingredients, events)
            };
        }

        private static ProgressionData BuildProgression(List<RecipeData> recipes)
        {
            var progression = LoadOrCreate<ProgressionData>("Progression/BusinessProgression");
            Wiring.SetList(progression, "recipes", recipes);
            PrototypeUpgradeBuilder.Fill(progression, recipes);
            return progression;
        }

        private static Dictionary<string, IngredientData> BuildIngredients()
        {
            var result = new Dictionary<string, IngredientData>();

            void Add(string id, string displayName, IngredientType type, IngredientHandling handling, int price,
                int max, string art, float scale = 1)
            {
                var asset = LoadOrCreate<IngredientData>("Ingredients/Ingredient_" + id);
                Wiring.Set(asset, "id", id);
                Wiring.Set(asset, "displayName", displayName);
                Wiring.Set(asset, "type", (int)type);
                Wiring.Set(asset, "handling", (int)handling);
                Wiring.Set(asset, "purchasePrice", price);
                Wiring.Set(asset, "unlockLevel", 1);
                // The first stock has to be bought with the starting money.
                Wiring.Set(asset, "startingQuantity", 0);
                Wiring.Set(asset, "maxPortions", max);
                Wiring.Set(asset, "icon", PrototypeSceneBuilder.Sprite("Ingredients/icon_" + art));
                if (type != IngredientType.Bread)
                {
                    Wiring.Set(asset, "layerSprite", PrototypeSceneBuilder.Sprite("Ingredients/layer_" + art));
                }
                Wiring.Set(asset, "layerScale", scale);
                result.Add(id, asset);
            }

            // Prices are per piece, because every piece is placed by hand.
            const IngredientHandling place = IngredientHandling.Place;
            Add("baguette", "Bánh mì", IngredientType.Bread, IngredientHandling.Bread, 3000, 1, "baguette");
            Add("pate", "Pate", IngredientType.Spread, IngredientHandling.SpreadWithKnife, 4000, 3, "pate");
            Add("pork", "Thịt nướng", IngredientType.Protein, place, 3000, 8, "pork", 1.25f);
            Add("cha_lua", "Chả lụa", IngredientType.Protein, place, 2000, 8, "chalua", 1.2f);
            Add("cucumber", "Dưa leo", IngredientType.Vegetable, IngredientHandling.CutFirst, 6000, 1, "cucumber");
            // Not in the catalog: slices only exist once the player has cut them.
            Add("cucumber_slice", "Lát dưa leo", IngredientType.Vegetable, place, 0, 8, "cucumber", 1.05f);
            Wiring.Set(result["cucumber_slice"], "icon", PrototypeSceneBuilder.Sprite("Ingredients/layer_cucumber"));
            Wiring.Set(result["cucumber"], "preparedForm", result["cucumber_slice"]);
            Add("pickles", "Đồ chua", IngredientType.Vegetable, place, 500, 8, "pickle", 1.15f);
            Add("coriander", "Ngò rí", IngredientType.Herb, place, 300, 8, "coriander");
            Add("chili", "Ớt", IngredientType.Spice, place, 300, 8, "chili", 1.1f);
            Add("mayonnaise", "Sốt mayonnaise", IngredientType.Spread, IngredientHandling.Squeeze, 1500, 3, "mayo");
            Add("butter", "Bơ", IngredientType.Spread, IngredientHandling.SpreadWithKnife, 2000, 3, "butter");
            // These come with the first recipe that needs them.
            Add("egg", "Trứng ốp la", IngredientType.Protein, place, 4000, 4, "egg", 1.1f);
            Add("meatball", "Xíu mại", IngredientType.Protein, place, 4000, 6, "meatball", 1.1f);
            Add("chicken", "Thịt gà", IngredientType.Protein, place, 3500, 8, "chicken", 1.2f);
            foreach (string id in new[] { "egg", "meatball", "chicken" }) Wiring.Set(result[id], "unlockLevel", 2);

            SetSpread(result["butter"], 0xFFE066, 0xE8B93A, 0f, 44, 2200, 0.6f);
            SetSpread(result["pate"], 0xAD6E50, 0x7F4631, 1f, 42, 2200, 0.6f);
            SetSpread(result["mayonnaise"], 0xFFFDF0, 0xD9CB9C, 0f, 13, 1300, 0.12f, 0.4f);
            return result;
        }

        private static void SetSpread(IngredientData ingredient, int color, int shade, float speckles, float brush,
            float loadLength, float target, float maximum = 1f)
        {
            var serialized = new SerializedObject(ingredient);
            SerializedProperty spread = serialized.FindProperty("spread");
            spread.FindPropertyRelative("color").colorValue = PrototypeSceneBuilder.Hex(color);
            spread.FindPropertyRelative("shade").colorValue = PrototypeSceneBuilder.Hex(shade);
            spread.FindPropertyRelative("speckles").floatValue = speckles;
            spread.FindPropertyRelative("brushRadius").floatValue = brush;
            spread.FindPropertyRelative("loadLength").floatValue = loadLength;
            spread.FindPropertyRelative("targetCoverage").floatValue = target;
            spread.FindPropertyRelative("maximumCoverage").floatValue = maximum;
            spread.FindPropertyRelative("maximumThickness").floatValue = new SpreadProfile().maximumThickness;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CustomerData Customer(string id, string displayName, string thanks, float patience, float influence = 1f)
        {
            var asset = LoadOrCreate<CustomerData>("Customers/Customer_" + id);
            Wiring.Set(asset, "id", id);
            Wiring.Set(asset, "displayName", displayName);
            Wiring.Set(asset, "neutralSprite", PrototypeSceneBuilder.Sprite("Characters/customer_" + id));
            Wiring.Set(asset, "happySprite", PrototypeSceneBuilder.Sprite("Characters/customer_" + id + "_happy"));
            Wiring.Set(asset, "unhappySprite", PrototypeSceneBuilder.Sprite("Characters/customer_" + id + "_sad"));
            Wiring.Set(asset, "thankYouLine", thanks);
            Wiring.Set(asset, "patience", patience);
            Wiring.Set(asset, "reputationInfluence", influence);
            Wiring.Set(asset, "feedback", PrototypeQualityBuilder.BuildCustomerFeedback(id));
            return asset;
        }

        public static T LoadOrCreate<T>(string relativePath) where T : ScriptableObject
        {
            string path = DataRoot + relativePath + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            // CreateAsset needs the folder to exist.
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder), System.IO.Path.GetFileName(folder));
            }
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Static font atlas with every Vietnamese letter, so no glyphs are rasterised on device.</summary>
        public static TMP_FontAsset LoadOrCreateFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSource);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 2048, 1024,
                AtlasPopulationMode.Dynamic, false);

            const string vietnamese = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";
            string characters = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray())
                + vietnamese + vietnamese.ToUpperInvariant() + "\u00A0–—‘’“”…×·₫";
            if (!font.TryAddCharacters(characters, out string missing))
            {
                Debug.LogWarning("Font is missing characters: " + missing);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;

            font.name = "Roboto-Bold SDF";
            AssetDatabase.CreateAsset(font, FontAsset);
            font.atlasTexture.name = "Roboto-Bold SDF Atlas";
            font.material.name = "Roboto-Bold SDF Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
