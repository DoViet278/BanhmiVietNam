using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Default data of the shop: every upgrade with its levels, and the five stages of the business.</summary>
    public static class PrototypeUpgradeBuilder
    {
        private class Level
        {
            public int Price;
            public (ShopStat stat, float amount)[] Bonuses = Array.Empty<(ShopStat, float)>();
            public int Reputation;
            public int Day;
            public int Shop;
            public (UpgradeData upgrade, int level)[] Upgrades = Array.Empty<(UpgradeData, int)>();
            public string[] Recipes = Array.Empty<string>();
        }

        public static void Fill(ProgressionData progression, List<RecipeData> recipes)
        {
            UpgradeData Upgrade(string id, UpgradeCategory category, string displayName, string icon, string description,
                string[] sceneSprites, params Level[] levels)
            {
                var asset = PrototypeDataBuilder.LoadOrCreate<UpgradeData>("Progression/Upgrade_" + id);
                Wiring.Set(asset, ("id", id), ("displayName", displayName), ("description", description), ("category", (int)category),
                    ("icon", PrototypeSceneBuilder.Sprite(icon)), ("available", true));
                Wiring.SetList(asset, "sceneSprites", sceneSprites.Select(item => (Object)PrototypeSceneBuilder.Sprite(item)));
                PrototypeQualityBuilder.Fill(asset, "levels", levels, (item, level) => Write(item, level, recipes));
                return asset;
            }
            string[] none = Array.Empty<string>();

            // ---- facilities
            UpgradeData sign = Upgrade("bigger_sign", UpgradeCategory.Facilities, "Biển hiệu", "Shop/icon_sign",
                "Biển to, đèn sáng, khách đi xa cũng thấy quán.", none,
                new Level { Price = 60000, Bonuses = new[] { (ShopStat.CustomersPerDay, 2f) } },
                new Level { Price = 130000, Shop = 2, Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f) } },
                new Level { Price = 260000, Shop = 3, Reputation = 150, Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f) } });
            UpgradeData storage = Upgrade("storage", UpgradeCategory.Facilities, "Tủ nguyên liệu", "Shop/icon_storage",
                "Chứa được nhiều hơn, đỡ phải đi chợ giữa buổi.", none,
                new Level { Price = 40000, Bonuses = new[] { (ShopStat.StorageCapacity, 15f) } },
                new Level { Price = 90000, Shop = 2, Bonuses = new[] { (ShopStat.StorageCapacity, 20f) } },
                new Level { Price = 200000, Shop = 3, Bonuses = new[] { (ShopStat.StorageCapacity, 30f) } });
            UpgradeData decoration = Upgrade("decoration", UpgradeCategory.Facilities, "Trang trí quầy", "Shop/icon_decor",
                "Quầy xinh thì ai đi ngang cũng muốn ghé.", new[] { "Environment/decor_1", "Environment/decor_2" },
                new Level { Price = 70000, Reputation = 30, Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f) } },
                new Level
                {
                    Price = 320000, Reputation = 500, Shop = 3,
                    Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f), (ShopStat.CustomerPatience, 0.1f) }
                });

            // ---- equipment
            UpgradeData oven = Upgrade("faster_oven", UpgradeCategory.Equipment, "Lò nướng", "Environment/toaster_oven",
                "Bánh vàng nhanh hơn và lâu cháy hơn.",
                new[] { "Environment/toaster_oven_2", "Environment/toaster_oven_3", "Environment/toaster_oven_4" },
                new Level { Price = 50000, Bonuses = new[] { (ShopStat.ToastingSpeed, 0.25f) } },
                new Level
                {
                    Price = 120000, Shop = 2,
                    Bonuses = new[] { (ShopStat.ToastingSpeed, 0.25f), (ShopStat.GoldenTime, 0.25f) }
                },
                new Level
                {
                    Price = 260000, Shop = 3,
                    Bonuses = new[] { (ShopStat.ToastingSpeed, 0.5f), (ShopStat.GoldenTime, 0.25f) }
                });
            UpgradeData chefKnife = Upgrade("chef_knife", UpgradeCategory.Equipment, "Dao thái", "Environment/knife_chef",
                "Dao bén, tay lỡ nghiêng một chút vẫn thái được.", none,
                new Level { Price = 45000, Bonuses = new[] { (ShopStat.CuttingTolerance, 0.15f) } },
                new Level { Price = 110000, Reputation = 100, Bonuses = new[] { (ShopStat.CuttingTolerance, 0.15f) } });
            UpgradeData spreader = Upgrade("butter_knife", UpgradeCategory.Equipment, "Dao phết và chai sốt", "Shop/icon_spread",
                "Lấy một lần phết được nhiều hơn.", none,
                new Level { Price = 40000, Bonuses = new[] { (ShopStat.SpreadLength, 0.25f) } },
                new Level { Price = 100000, Shop = 2, Bonuses = new[] { (ShopStat.SpreadLength, 0.25f) } },
                new Level { Price = 220000, Shop = 4, Bonuses = new[] { (ShopStat.SpreadLength, 0.5f) } });

            // ---- customer service
            UpgradeData chairs = Upgrade("waiting_area", UpgradeCategory.CustomerService, "Ghế chờ", "Shop/icon_chairs",
                "Có chỗ ngồi thì khách chờ vui vẻ hơn.", none,
                new Level { Price = 50000, Bonuses = new[] { (ShopStat.CustomerPatience, 0.15f) } },
                new Level { Price = 120000, Shop = 2, Bonuses = new[] { (ShopStat.CustomerPatience, 0.15f) } },
                new Level { Price = 240000, Shop = 4, Bonuses = new[] { (ShopStat.CustomerPatience, 0.2f) } });
            UpgradeData menu = Upgrade("menu_board", UpgradeCategory.CustomerService, "Bảng thực đơn", "Shop/icon_menu",
                "Nhiều món ngon thì phải khoe cho khách biết.", none,
                new Level { Price = 60000, Recipes = new[] { "egg" }, Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f) } },
                new Level { Price = 180000, Recipes = new[] { "chicken" }, Shop = 3, Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f) } });
            UpgradeData counter = Upgrade("serving_counter", UpgradeCategory.CustomerService, "Quầy phục vụ", "Shop/icon_counter",
                "Thêm chỗ đứng chờ, đón được nhiều khách hơn.", none,
                new Level { Price = 110000, Shop = 2, Upgrades = new[] { (chairs, 1) }, Bonuses = new[] { (ShopStat.CustomersPerDay, 1f) } });

            // ---- stages
            UpgradeData stage = Upgrade("shop_stage", UpgradeCategory.Expansion, "Mở rộng quán", "Shop/stage_cart",
                "Đưa quán lên một cấp mới.", none,
                new Level
                {
                    Price = 120000, Reputation = 50, Day = 3,
                    Bonuses = new[] { (ShopStat.StorageCapacity, 10f), (ShopStat.CustomerPatience, 0.05f) }
                },
                new Level
                {
                    Price = 300000, Reputation = 150, Day = 6, Upgrades = new[] { (sign, 2) },
                    Bonuses = new[] { (ShopStat.StorageCapacity, 15f), (ShopStat.CustomerAttraction, 0.05f) }
                },
                new Level
                {
                    Price = 650000, Reputation = 300, Day = 10, Upgrades = new[] { (oven, 2) }, Recipes = new[] { "cold_cuts" },
                    Bonuses = new[] { (ShopStat.CustomersPerDay, 1f), (ShopStat.StorageCapacity, 20f) }
                },
                new Level
                {
                    Price = 1200000, Reputation = 500, Day = 15, Upgrades = new[] { (counter, 1) }, Recipes = new[] { "special" },
                    Bonuses = new[] { (ShopStat.CustomerAttraction, 0.05f), (ShopStat.CustomerPatience, 0.1f), (ShopStat.StorageCapacity, 30f) }
                });
            Wiring.SetList(progression, "upgrades", new Object[] { sign, storage, decoration, oven, chefKnife, spreader, chairs, menu, counter, stage });
            Wiring.Set(progression, "stageUpgrade", stage);

            Wiring.SetList(progression, "stages", new Object[]
            {
                Stage("basic_cart", ShopType.BasicCart, "Xe Bánh Mì Nhỏ", "Nơi mọi chuyện bắt đầu.", "Environment/food_cart", null,
                    "Xe đẩy một mình lo hết"),
                Stage("upgraded_cart", ShopType.UpgradedCart, "Xe Bánh Mì Mới", "Xe lớn hơn, có mái che mát mẻ.", "Shop/stage_cart", "cart",
                    "Mái che mới cho quầy", "Mở nâng cấp cấp 2"),
                Stage("stall", ShopType.Stall, "Sạp Bánh Mì", "Có chỗ đứng cố định, kệ bánh đầy ắp.", "Shop/stage_stall", "stall",
                    "Sạp cố định có kệ bánh", "Mở nâng cấp cấp 3"),
                Stage("shop", ShopType.Shop, "Tiệm Bánh Mì", "Tiệm có mặt bằng đàng hoàng.", "Shop/stage_shop", "shop",
                    "Mặt bằng riêng trong nhà", "Mở dao phết và ghế chờ cấp 3"),
                Stage("brand", ShopType.Brand, "Thương Hiệu Bánh Mì", "Cả thành phố đều biết tên quán.", "Shop/stage_brand", "brand",
                    "Tiệm lớn mang thương hiệu riêng")
            });
        }

        private static ShopStageData Stage(string id, ShopType type, string displayName, string description, string preview,
            string look, params string[] features)
        {
            var asset = PrototypeDataBuilder.LoadOrCreate<ShopStageData>("Progression/Stage_" + id);
            Wiring.Set(asset, ("type", (int)type), ("displayName", displayName), ("description", description),
                ("previewImage", PrototypeSceneBuilder.Sprite(preview)));
            // The first stage keeps the pictures of the scene.
            if (look != null)
            {
                Wiring.Set(asset, ("background", PrototypeSceneBuilder.Sprite("Environment/background_" + look)),
                    ("counter", PrototypeSceneBuilder.Sprite("Environment/counter_" + look)));
            }
            PrototypeQualityBuilder.Fill(asset, "features", features, (item, value) => item.stringValue = value);
            return asset;
        }

        private static void Write(SerializedProperty item, Level level, List<RecipeData> recipes)
        {
            item.FindPropertyRelative("price").intValue = level.Price;
            WriteList(item.FindPropertyRelative("bonuses"), level.Bonuses, (entry, value) =>
            {
                entry.FindPropertyRelative("stat").intValue = (int)value.stat;
                entry.FindPropertyRelative("amount").floatValue = value.amount;
            });
            item.FindPropertyRelative("unlockedIngredients").arraySize = 0;
            item.FindPropertyRelative("unlockedRecipes").arraySize = 0;
            SerializedProperty needed = item.FindPropertyRelative("requirements");
            needed.FindPropertyRelative("reputation").intValue = level.Reputation;
            needed.FindPropertyRelative("businessDay").intValue = level.Day;
            needed.FindPropertyRelative("shopLevel").intValue = level.Shop;
            WriteList(needed.FindPropertyRelative("upgrades"), level.Upgrades, (entry, value) =>
            {
                entry.FindPropertyRelative("upgrade").objectReferenceValue = value.upgrade;
                entry.FindPropertyRelative("level").intValue = value.level;
            });
            WriteList(needed.FindPropertyRelative("recipes"), level.Recipes,
                (entry, id) => entry.objectReferenceValue = recipes.First(recipe => recipe.Id == id));
        }

        private static void WriteList<T>(SerializedProperty list, T[] values, Action<SerializedProperty, T> write)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) write(list.GetArrayElementAtIndex(i), values[i]);
        }
    }
}
