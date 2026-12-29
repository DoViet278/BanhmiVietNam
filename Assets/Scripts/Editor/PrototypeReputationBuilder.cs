using System;
using System.Collections.Generic;
using UnityEditor;

namespace BanhMi.EditorTools
{
    /// <summary>Default data of the reputation: levels, rewards, points per order and what customers say.</summary>
    public static class PrototypeReputationBuilder
    {
        private struct Unlock
        {
            public string Id;
            public ReputationUnlockType Type;
            public string Name;
            public CustomerData Customer;
            /// <summary>Exists in the game. Always the case for customers.</summary>
            public bool Available;
        }

        private struct Level
        {
            public string Name;
            public int Points;
            public string Description;
            public string Message;
            public float Customers;
            public int Money;
            public Unlock[] Unlocks;
            public string[] Remarks;
        }

        public static ReputationConfig Build(CustomerData office, CustomerData reviewer)
        {
            var config = PrototypeDataBuilder.LoadOrCreate<ReputationConfig>("Reputation/ReputationConfig");
            PrototypeQualityBuilder.Fill(config, "levels", new[]
            {
                new Level
                {
                    Name = "Quán Mới Mở", Points = 0, Customers = 1f, Description = "Quầy bánh mì vừa mới khai trương.",
                    Message = "Quầy bánh mì đã mở cửa!", Unlocks = Array.Empty<Unlock>(), Remarks = Array.Empty<string>()
                },
                new Level
                {
                    Name = "Quán Được Chú Ý", Points = 50, Customers = 1.1f, Money = 20000,
                    Description = "Nhiều người bắt đầu biết tới quán.",
                    Message = "Quán bắt đầu được nhiều người biết tới!",
                    Unlocks = new[]
                    {
                        new Unlock { Id = "customer_office", Name = "Khách mới: " + office.DisplayName + " (dân văn phòng)", Customer = office },
                        RecipeAt("cold_cuts", "Bánh mì thịt nguội")
                    },
                    Remarks = new[] { "Hàng xóm chỉ mình tới đây nè.", "Dạo này hay nghe nhắc quán mình lắm." }
                },
                new Level
                {
                    Name = "Quán Đông Khách", Points = 150, Customers = 1.2f, Money = 40000,
                    Description = "Địa chỉ ăn sáng quen thuộc của cả khu.",
                    Message = "Khách xếp hàng mỗi ngày rồi đó!",
                    Unlocks = new[] { RecipeAt("chicken", "Bánh mì gà") },
                    Remarks = new[] { "Quán đông ghê, chắc là ngon lắm!", "Đi ngang thấy đông nên mình ghé liền." }
                },
                new Level
                {
                    Name = "Quán Ruột Khu Phố", Points = 300, Customers = 1.35f, Money = 60000,
                    Description = "Khách quen ngày nào cũng ghé.",
                    Message = "Cả khu phố đều mê bánh mì của bạn!",
                    Unlocks = new[]
                    {
                        new Unlock { Id = "customer_reviewer", Name = "Khách mới: " + reviewer.DisplayName + " (chuyên review món ăn)", Customer = reviewer },
                        RecipeAt("special", "Bánh mì đặc biệt"),
                        new Unlock { Id = "special_orders", Type = ReputationUnlockType.SpecialOrder, Name = "Đơn hàng đặc biệt" }
                    },
                    Remarks = new[] { "Cả xóm ai cũng khen bánh ở đây!", "Bánh mì là phải ghé quán này thôi." }
                },
                new Level
                {
                    Name = "Thương Hiệu Nổi Tiếng", Points = 500, Customers = 1.5f, Money = 100000,
                    Description = "Nhắc tới bánh mì là nhắc tới quán.",
                    Message = "Bánh mì của bạn đã thành thương hiệu!",
                    Unlocks = new[] { new Unlock { Id = "decoration_premium", Type = ReputationUnlockType.ShopUpgrade, Available = true, Name = "Trang trí quầy cao cấp" } },
                    Remarks = new[] { "Đi xa tới đây chỉ để ăn bánh của quán!", "Quán nổi tiếng quá trời, giờ mới được thử." }
                }
            }, Write);
            PrototypeQualityBuilder.Fill(config, "ratingChanges", new[]
            {
                (QualityRating.Excellent, 5), (QualityRating.Good, 3), (QualityRating.Average, 1), (QualityRating.Poor, -2)
            }, (item, value) =>
            {
                item.FindPropertyRelative("rating").intValue = (int)value.Item1;
                item.FindPropertyRelative("change").intValue = value.Item2;
            });
            PrototypeQualityBuilder.Fill(config, "doubtfulRemarks", new[]
            {
                "Nghe nói dạo này bánh hơi thất thường…", "Bạn mình chê bữa trước, nay mình thử coi sao."
            }, (item, line) => item.stringValue = line);
            return config;
        }

        /// <summary>
        /// Only announces the recipe on the reputation screens. When it opens is decided by its RecipeUnlockData.
        /// </summary>
        private static Unlock RecipeAt(string id, string name) => new Unlock
        {
            Id = "recipe_" + id, Type = ReputationUnlockType.Recipe, Name = "Công thức: " + name, Available = true
        };

        private static void Write(SerializedProperty item, Level level)
        {
            item.FindPropertyRelative("displayName").stringValue = level.Name;
            item.FindPropertyRelative("requiredPoints").intValue = level.Points;
            item.FindPropertyRelative("description").stringValue = level.Description;
            item.FindPropertyRelative("congratulation").stringValue = level.Message;
            item.FindPropertyRelative("customerMultiplier").floatValue = level.Customers;
            item.FindPropertyRelative("moneyReward").intValue = level.Money;
            WriteList(item.FindPropertyRelative("customerRemarks"), level.Remarks, (line, text) => line.stringValue = text);
            WriteList(item.FindPropertyRelative("unlocks"), level.Unlocks, (entry, unlock) =>
            {
                entry.FindPropertyRelative("id").stringValue = unlock.Id;
                entry.FindPropertyRelative("type").intValue = (int)unlock.Type;
                entry.FindPropertyRelative("displayName").stringValue = unlock.Name;
                entry.FindPropertyRelative("available").boolValue = unlock.Available || unlock.Customer != null;
                entry.FindPropertyRelative("customer").objectReferenceValue = unlock.Customer;
            });
        }

        private static void WriteList<T>(SerializedProperty list, IReadOnlyList<T> values, Action<SerializedProperty, T> write)
        {
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) write(list.GetArrayElementAtIndex(i), values[i]);
        }
    }
}
