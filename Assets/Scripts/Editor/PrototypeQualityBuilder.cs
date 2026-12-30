using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Default data of the sandwich evaluation: weights, ratings, texts and bonuses.</summary>
    public static class PrototypeQualityBuilder
    {
        public static QualityEvaluationConfig BuildConfig(Dictionary<string, IngredientData> ingredients)
        {
            var config = PrototypeDataBuilder.LoadOrCreate<QualityEvaluationConfig>("Quality/QualityEvaluationConfig");
            Fill(config, "criteria", new[]
            {
                (QualityCriterionId.IngredientAccuracy, "Đúng nguyên liệu", 30f, (string)null),
                (QualityCriterionId.Quantity, "Đúng số lượng", 15f, null),
                (QualityCriterionId.Toasting, "Nướng bánh", 15f, null),
                (QualityCriterionId.Butter, "Phết bơ", 10f, "butter"),
                (QualityCriterionId.Pate, "Phết pate", 10f, "pate"),
                (QualityCriterionId.Sauce, "Sốt mayonnaise", 10f, "mayonnaise"),
                (QualityCriterionId.Vegetables, "Cắt rau củ", 10f, null),
                (QualityCriterionId.Placement, "Cách xếp nhân", 5f, null),
                (QualityCriterionId.Time, "Thời gian", 5f, null)
            }, (item, value) =>
            {
                item.FindPropertyRelative("id").intValue = (int)value.Item1;
                item.FindPropertyRelative("displayName").stringValue = value.Item2;
                item.FindPropertyRelative("weight").floatValue = value.Item3;
                item.FindPropertyRelative("spread").objectReferenceValue = value.Item4 != null ? ingredients[value.Item4] : null;
            });
            Fill(config, "ratings", new[]
            {
                (QualityRating.Excellent, "Xuất sắc", 90, 3, CustomerMood.Happy, 0x3E9E41),
                (QualityRating.Good, "Ngon", 75, 2, CustomerMood.Happy, 0x7DB52E),
                (QualityRating.Average, "Tạm được", 50, 1, CustomerMood.Neutral, 0xE8952A),
                (QualityRating.Poor, "Chưa đạt", 0, 0, CustomerMood.Unhappy, 0xC62F2A)
            }, (item, value) =>
            {
                item.FindPropertyRelative("rating").intValue = (int)value.Item1;
                item.FindPropertyRelative("displayName").stringValue = value.Item2;
                item.FindPropertyRelative("minimumScore").intValue = value.Item3;
                item.FindPropertyRelative("stars").intValue = value.Item4;
                item.FindPropertyRelative("mood").intValue = (int)value.Item5;
                item.FindPropertyRelative("color").colorValue = PrototypeSceneBuilder.Hex(value.Item6);
            });
            return config;
        }

        public static RewardConfig BuildRewards()
        {
            var rewards = PrototypeDataBuilder.LoadOrCreate<RewardConfig>("Quality/RewardConfig");
            Fill(rewards, "qualityBonus", new[] { (90, 0.1f), (75, 0.05f) }, (item, value) =>
            {
                item.FindPropertyRelative("minimumScore").intValue = value.Item1;
                item.FindPropertyRelative("bonusShare").floatValue = value.Item2;
            });
            return rewards;
        }

        public static QualityFeedbackData BuildFeedback()
        {
            var feedback = PrototypeDataBuilder.LoadOrCreate<QualityFeedbackData>("Quality/QualityFeedback");
            Fill(feedback, "texts", new[]
            {
                (FeedbackCode.AllIngredientsRight, "Đủ và đúng nguyên liệu"),
                (FeedbackCode.QuantitiesRight, "Số lượng nhân chuẩn"),
                (FeedbackCode.ToastPerfect, "Bánh vàng giòn"),
                (FeedbackCode.SpreadExcellent, "{ingredient} phết đều tay"),
                (FeedbackCode.CutsGood, "Lát dưa leo cắt đều"),
                (FeedbackCode.PlacementNeat, "Nhân xếp gọn gàng"),
                (FeedbackCode.ServiceFast, "Phục vụ nhanh"),

                (FeedbackCode.IngredientMissing, "Thiếu {ingredient}"),
                (FeedbackCode.IngredientUnwanted, "Khách không gọi {ingredient}"),
                (FeedbackCode.TooFew, "{ingredient} còn ít: {actual}/{expected}"),
                (FeedbackCode.TooMany, "{ingredient} bị dư: {actual}/{expected}"),
                (FeedbackCode.BreadRaw, "Bánh chưa nướng"),
                (FeedbackCode.BreadClearlyUnder, "Bánh nướng chưa tới"),
                (FeedbackCode.BreadSlightlyUnder, "Bánh hơi nhạt, nướng thêm chút"),
                (FeedbackCode.BreadSlightlyOver, "Bánh hơi sậm, lấy ra sớm hơn"),
                (FeedbackCode.BreadBurnt, "Bánh bị cháy"),
                (FeedbackCode.SpreadAlmostNone, "Gần như không có {ingredient}"),
                (FeedbackCode.SpreadThin, "{ingredient} phết còn ít"),
                (FeedbackCode.SpreadSlightlyThin, "{ingredient} phết chưa kín bánh"),
                (FeedbackCode.SpreadUneven, "{ingredient} phết chưa đều"),
                (FeedbackCode.SpreadTooMuch, "{ingredient} phết quá nhiều"),
                (FeedbackCode.CutsTooThin, "{actual}/{expected} lát dưa leo quá mỏng"),
                (FeedbackCode.CutsTooThick, "{actual}/{expected} lát dưa leo quá dày"),
                (FeedbackCode.PiecesOutside, "Nhân bị lòi ra ngoài bánh"),
                (FeedbackCode.PiecesPiled, "Nhân xếp chồng một chỗ"),
                (FeedbackCode.PiecesNarrow, "Nhân dồn về một phía"),
                (FeedbackCode.ServiceSlow, "Khách chờ hơi lâu"),
                (FeedbackCode.PatienceExpired, "Khách chờ quá lâu")
            }, (item, value) =>
            {
                item.FindPropertyRelative("code").intValue = (int)value.Item1;
                item.FindPropertyRelative("text").stringValue = value.Item2;
            });
            return feedback;
        }

        public static CustomerFeedbackData BuildCustomerFeedback(string customer)
        {
            var asset = PrototypeDataBuilder.LoadOrCreate<CustomerFeedbackData>("Customers/Feedback_" + customer);
            void Lines(string field, params string[] lines) =>
                Fill(asset, field, lines, (item, line) => item.stringValue = line);

            switch (customer)
            {
                case "student":
                    Lines("excellent", "Ngon quá! Em cảm ơn ạ!", "Trời ơi, ngon xỉu luôn! Mai em rủ cả lớp tới.");
                    Lines("good", "Ngon đó ạ! Em cảm ơn nhiều.", "Bánh ngon, lần sau em ghé nữa.");
                    Lines("average", "Dạ, cũng được ạ.", "Ăn đỡ đói thôi, chưa giống em gọi lắm.");
                    Lines("poor", "Ủa, bánh này hơi lạ ạ…", "Dạ thôi, lần sau em đợi quán làm kỹ hơn.");
                    break;
                case "worker":
                    Lines("excellent", "Đúng vị rồi. Cảm ơn chủ quán!", "Bánh chất lượng! Ăn xong làm việc khỏe re.");
                    Lines("good", "Được đó chủ quán, chắc bụng!", "Ngon, đáng tiền. Cảm ơn nha!");
                    Lines("average", "Ừ, cũng tạm. Ráng thêm chút nha.", "Ăn được, mà chưa đã lắm.");
                    Lines("poor", "Làm vậy sao no nổi chủ quán ơi.", "Bữa nay bánh dở rồi. Làm kỹ lại nha.");
                    break;
                case "office":
                    Lines("excellent", "Xuất sắc! Trưa mai chị đặt cho cả phòng luôn.", "Vừa ngon vừa gọn, đúng gu dân văn phòng!");
                    Lines("good", "Ngon đó em, chị kịp giờ họp rồi!", "Ổn lắm, mai chị ghé tiếp nha.");
                    Lines("average", "Cũng được em, mà chị mong hơn chút.", "Tạm ổn. Lần sau làm kỹ hơn nha em.");
                    Lines("poor", "Chị nghe khen dữ lắm mà… hơi thất vọng nha.", "Bánh này chị không dám mời đồng nghiệp đâu.");
                    break;
                case "reviewer":
                    Lines("excellent", "Quá đỉnh! Bài này chắc chắn năm sao!", "Phải quay lại thêm tập nữa mới đã!");
                    Lines("good", "Ngon! Mình sẽ giới thiệu quán cho mọi người.", "Bốn sao nha chủ quán, rất đáng thử!");
                    Lines("average", "Tạm ổn, mà chưa có gì để kể nhiều.", "Mình sẽ ghi là quán còn cần cố gắng.");
                    Lines("poor", "Chắc mình phải viết thật là bánh chưa đạt.", "Tiếc quá, hôm nay không quay được gì rồi.");
                    break;
                case "uncle":
                    Lines("excellent", "Chà, vừa miệng chú rồi đó!", "Chú kén ăn lắm, mà ổ này chú chịu.");
                    Lines("good", "Được, tay nghề khá đó con.", "Ngon. Chú sẽ ghé nữa.");
                    Lines("average", "Tạm thôi con. Chú ăn kỹ lắm nghen.", "Ăn được, mà chưa đúng ý chú.");
                    Lines("poor", "Vậy là chưa được rồi con ơi.", "Chú dặn kỹ mà con làm vầy hả?");
                    break;
                case "market":
                    Lines("excellent", "Ngon hết sẩy! Đi chợ về mà có ổ này là khỏe.", "Trời, ngon dữ thần!");
                    Lines("good", "Ngon đó nha, cảm ơn em!", "Được lắm, chị ăn ngon miệng ghê.");
                    Lines("average", "Cũng được em ha.", "Ăn đỡ cũng được, chị đang vội.");
                    Lines("poor", "Bánh này chưa ổn rồi em ơi.", "Uổng ghê, chị tưởng ngon hơn.");
                    break;
                case "rider":
                    Lines("excellent", "Quá đã! Có sức chạy tới chiều luôn!", "Ngon số một, cảm ơn quán!");
                    Lines("good", "Ngon, chắc bụng. Cảm ơn nha!", "Ổn áp đó, mình chạy tiếp đây!");
                    Lines("average", "Cũng tạm, ăn lấy sức chạy đơn.", "Được, mà chưa đã lắm.");
                    Lines("poor", "Thôi rồi, bánh vầy sao chạy nổi.", "Hơi thất vọng nha quán ơi.");
                    break;
                case "tourist":
                    Lines("excellent", "Tuyệt vời! Bánh mì Việt Nam số một!", "Ngon quá! Tôi phải chụp hình lại!");
                    Lines("good", "Rất ngon! Cảm ơn bạn!", "Ngon lắm, tôi thích món này!");
                    Lines("average", "Cũng được. Cảm ơn bạn.", "Khá lạ miệng.");
                    Lines("poor", "Ồ… không giống tôi tưởng.", "Chắc là tôi chưa quen vị này.");
                    break;
                default:
                    Lines("excellent", "Ngon quá! Mai cô lại ghé nha.", "Khéo tay ghê! Để cô kể cho cả xóm biết.");
                    Lines("good", "Ngon đó con, cô ưng bụng.", "Khá lắm! Chút xíu nữa là hết chê.");
                    Lines("average", "Tạm được con ơi, ráng thêm nha.", "Cũng ăn được, mà chưa đúng ý cô.");
                    Lines("poor", "Chưa được rồi con. Để ý chút nha.", "Bánh này cô ăn không quen. Tập thêm nghen con.");
                    break;
            }
            return asset;
        }

        public static void Fill<T>(Object target, string field, IReadOnlyList<T> values, Action<SerializedProperty, T> write)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty list = serialized.FindProperty(field)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) write(list.GetArrayElementAtIndex(i), values[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
