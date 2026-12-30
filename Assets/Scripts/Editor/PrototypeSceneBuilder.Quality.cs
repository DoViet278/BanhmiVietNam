using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the next-step line, the evaluation and the result screen.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void BuildQuality(RectTransform root, Workspace workspace, CookingManager cooking, OrderManager orders,
            GameManager game, SpreadingController spreading, CucumberCuttingController cutting,
            PrototypeDataBuilder.PrototypeData data)
        {
            var evaluator = AddSystem<CookingProgressEvaluator>(workspace.Systems);
            Wiring.Set(evaluator, ("cooking", cooking), ("orders", orders), ("interaction", workspace.Interaction),
                ("toasting", workspace.Toasting), ("spreading", spreading), ("cutting", cutting),
                ("bowl", root.GetComponentInChildren<SliceBowl>()));

            Image bar = Panel("NextStep", root, new Color(0.24f, 0.11f, 0.05f, 0.55f));
            Place(bar.rectTransform, Middle, new Vector2(-166, -228), new Vector2(690, 60));
            TMP_Text step = Label("Step", bar.transform, "Kéo bánh mì vào lò nướng", 34, Cream);
            Stretch(step.rectTransform, 20, 4, 20, 4);
            AutoSize(step, 24, 34);
            Wiring.Set(bar.gameObject.AddComponent<NextStepUI>(), ("evaluator", evaluator), ("label", step));

            SliceBowl bowl = root.GetComponentInChildren<SliceBowl>();
            var judge = AddSystem<OrderEvaluator>(orders.transform.parent.gameObject);
            Wiring.Set(judge, ("orders", orders), ("progress", orders.transform.parent.GetComponentInChildren<GameProgress>()),
                ("config", data.Quality), ("feedback", data.QualityTexts), ("rewards", data.Rewards),
                ("business", data.Business), ("events", orders.transform.parent.GetComponentInChildren<DailyEventEffects>()), ("regulars", orders.transform.parent.GetComponentInChildren<RegularCustomerManager>()), ("toastSettings", data.Toast), ("cuttingSettings", data.Cutting));
            Wiring.SetList(judge, "sources",
                new Object[] { cooking, workspace.Toasting, spreading, bowl, workspace.Placement });

            var timer = AddSystem<OrderTimer>(orders.transform.parent.gameObject);
            Wiring.Set(timer, ("orders", orders), ("cooking", cooking), ("interaction", workspace.Interaction));
        }

        private static void BuildQualityResult(RectTransform canvas, GameManager game, CookingManager cooking,
            Workspace workspace, PrototypeDataBuilder.PrototypeData data)
        {
            RectTransform backdrop = Screen("QualityResult", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("Result", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1740));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text title = Label("ResultTitle", window.transform, "Kết quả đơn số 1", 54, Red);
            Place(title.rectTransform, top, new Vector2(0, -62), new Vector2(880, 76));

            // ---- customer
            Image portrait = Picture("Portrait", window.transform, "Characters/customer_student");
            Place(portrait.rectTransform, top, new Vector2(-372, -218), new Vector2(190, 230));
            Image bubble = Panel("Comment", window.transform, Color.white);
            Place(bubble.rectTransform, top, new Vector2(104, -212), new Vector2(700, 188));
            Outline(bubble.transform);
            TMP_Text customerName = Label("ResultCustomerName", bubble.transform, "Linh", 34, Orange);
            TopStrip(customerName.rectTransform, 18, 44);
            customerName.alignment = TextAlignmentOptions.Left;
            TMP_Text comment = Label("ResultComment", bubble.transform, "Ngon quá!", 38, Ink);
            Stretch(comment.rectTransform, 34, 18, 28, 64);
            comment.alignment = TextAlignmentOptions.Left;
            AutoSize(comment, 26, 38);

            // ---- the sandwich itself
            Image plate = Panel("PreviewBack", window.transform, new Color(0.91f, 0.46f, 0.16f, 0.18f));
            Place(plate.rectTransform, top, new Vector2(-222, -458), new Vector2(490, 268));
            RectTransform sandwich = Rect("SandwichPreview", plate.transform);
            Place(sandwich, Middle, new Vector2(0, 2), new Vector2(900, 500));
            sandwich.localScale = Vector3.one * 0.5f;
            var preview = plate.gameObject.AddComponent<SandwichPreviewUI>();
            Wiring.Set(preview, "container", sandwich);

            // ---- score
            var stars = new Object[3];
            for (int i = 0; i < stars.Length; i++)
            {
                Image star = Picture("Star" + (i + 1), window.transform, "UI/icon_star");
                Place(star.rectTransform, top, new Vector2(250 + (i - 1) * 104, -364), new Vector2(92, 92));
                stars[i] = star;
            }
            TMP_Text score = Label("ResultScore", window.transform, "100", 108, Orange);
            Place(score.rectTransform, top, new Vector2(250, -462), new Vector2(400, 134));
            Image badge = Panel("RatingBadge", window.transform, Green);
            Place(badge.rectTransform, top, new Vector2(250, -556), new Vector2(330, 72));
            TMP_Text rating = Label("Rating", badge.transform, "Xuất sắc", 42, Color.white);
            Stretch(rating.rectTransform, 16, 4, 16, 4);
            AutoSize(rating, 28, 42);

            // ---- breakdown
            var list = Rect("Criteria", window.transform).gameObject.AddComponent<VerticalLayoutGroup>();
            var listRect = (RectTransform)list.transform;
            Place(listRect, top, new Vector2(0, -830), new Vector2(900, 440));
            Configure(list, 4, new RectOffset());
            list.childForceExpandHeight = false;
            list.childAlignment = TextAnchor.MiddleCenter;
            var rows = new Object[data.Quality.Criteria.Count];
            for (int i = 0; i < rows.Length; i++) rows[i] = BuildCriterionRow(list.transform, i);

            // ---- feedback
            RectTransform feedback = Rect("Feedback", window.transform);
            Place(feedback, top, new Vector2(0, -1190), new Vector2(920, 260));
            var feedbackGroup = feedback.gameObject.AddComponent<CanvasGroup>();
            TMP_Text Column(string name, string caption, float x, Color color)
            {
                Image panel = Panel(name + "Panel", feedback, Color.white);
                Place(panel.rectTransform, Middle, new Vector2(x, 0), new Vector2(452, 260));
                TMP_Text heading = Label("Caption", panel.transform, caption, 34, color);
                TopStrip(heading.rectTransform, 12, 46);
                TMP_Text text = Label(name, panel.transform, "…", 32, Ink);
                Stretch(text.rectTransform, 24, 14, 20, 62);
                text.alignment = TextAlignmentOptions.TopLeft;
                AutoSize(text, 22, 32);
                return text;
            }
            TMP_Text positive = Column("PositiveFeedback", "Điểm tốt", -234, Green);
            TMP_Text negative = Column("NegativeFeedback", "Cần cải thiện", 234, Red);

            // ---- money
            Image purse = Panel("Reward", window.transform, new Color(0.91f, 0.46f, 0.16f, 0.18f));
            Place(purse.rectTransform, top, new Vector2(0, -1424), new Vector2(920, 172));
            TMP_Text details = Label("RewardDetails", purse.transform, "Giá bán: 0đ", 34, Ink);
            Stretch(details.rectTransform, 30, 12, 450, 12);
            details.alignment = TextAlignmentOptions.Left;
            AutoSize(details, 20, 34);
            Image coin = Picture("Coin", purse.transform, "UI/icon_coin");
            Place(coin.rectTransform, new Vector2(1, 0.5f), new Vector2(-385, 0), new Vector2(96, 96));
            TMP_Text total = Label("RewardTotal", purse.transform, "+0đ", 64, Green);
            Place(total.rectTransform, new Vector2(1, 0.5f), new Vector2(-172, 0), new Vector2(310, 100));
            AutoSize(total, 38, 64);

            Button next = LabelledButton("ContinueButton", window.transform, Green, "Tiếp tục", null);
            Place((RectTransform)next.transform, new Vector2(0.5f, 0), new Vector2(0, 118), new Vector2(620, 140));

            var ui = host.gameObject.AddComponent<QualityResultUI>();
            Wiring.Set(ui, ("game", game), ("cooking", cooking), ("interaction", workspace.Interaction), ("config", data.Quality),
                ("reputation", game.transform.root.GetComponentInChildren<ReputationManager>()),
                ("regulars", game.transform.root.GetComponentInChildren<RegularCustomerManager>()),
                ("sandwichView", workspace.SandwichView), ("root", backdrop.gameObject), ("window", window.rectTransform),
                ("preview", preview), ("titleText", title), ("continueButton", next), ("portrait", portrait),
                ("customerNameText", customerName), ("commentText", comment), ("scoreText", score), ("badge", badge),
                ("ratingText", rating), ("feedbackGroup", feedbackGroup), ("positiveText", positive),
                ("negativeText", negative), ("coin", coin.rectTransform), ("rewardDetailText", details),
                ("rewardTotalText", total));
            Wiring.SetList(ui, "stars", stars);
            Wiring.SetList(ui, "rows", rows);
            backdrop.gameObject.SetActive(false);
        }

        private static QualityCriterionRowUI BuildCriterionRow(Transform parent, int index)
        {
            RectTransform row = Row("Criterion" + index, parent, 44);
            TMP_Text name = Label("Name", row, "Tiêu chí", 32, Ink);
            Stretch(name.rectTransform, 10, 0, 500, 0);
            name.alignment = TextAlignmentOptions.Left;
            AutoSize(name, 24, 32);
            Image track = Panel("Track", row, new Color(0.24f, 0.11f, 0.05f, 0.18f));
            track.pixelsPerUnitMultiplier = 4;
            Stretch(track.rectTransform, 410, 10, 100, 10);
            Image bar = Panel("Bar", track.transform, Green);
            bar.pixelsPerUnitMultiplier = 4;
            Stretch(bar.rectTransform);
            TMP_Text value = Label("Score", row, "100", 34, Ink);
            Stretch(value.rectTransform, 806, 0, 6, 0);
            value.alignment = TextAlignmentOptions.Right;

            var ui = row.gameObject.AddComponent<QualityCriterionRowUI>();
            Wiring.Set(ui, ("nameText", name), ("bar", bar), ("scoreText", value));
            return ui;
        }
    }
}
