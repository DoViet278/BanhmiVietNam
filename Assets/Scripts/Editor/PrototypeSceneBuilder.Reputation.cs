using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the reputation systems, the strip under the top bar, the details and the level-up screen.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void AddReputationSystems(GameObject systems, OrderManager orders, GameManager game,
            DailyReportManager accounts, PrototypeDataBuilder.PrototypeData data)
        {
            var reputation = AddSystem<ReputationManager>(systems);
            Wiring.Set(reputation, ("orders", orders), ("game", game), ("config", data.Reputation));
            var rewards = AddSystem<ReputationRewardManager>(systems);
            Wiring.Set(rewards, ("reputation", reputation), ("accounts", accounts));
            var effects = AddSystem<ReputationEffects>(systems);
            Wiring.Set(effects, "reputation", reputation);
            Wiring.Set(orders, "reputationRewards", rewards);
            Wiring.Set(game, "reputation", effects);
        }

        private static RectTransform ProgressBar(string name, Transform parent, out RectTransform track)
        {
            Image back = Panel(name + "Track", parent, new Color(0.24f, 0.11f, 0.05f, 0.22f));
            back.pixelsPerUnitMultiplier = 2;
            track = back.rectTransform;
            Image fill = Panel(name, back.transform, Hex(0xFFB81C));
            fill.pixelsPerUnitMultiplier = 2;
            Stretch(fill.rectTransform);
            return fill.rectTransform;
        }

        private static void BuildReputationBar(RectTransform row, RectTransform customerArea, GameObject systems, ReputationDetailsUI details,
            PrototypeDataBuilder.PrototypeData data)
        {
            Image panel = Panel("ReputationButton", row, Cream);
            panel.raycastTarget = true;
            Stretch(panel.rectTransform);
            var button = panel.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Outline(panel.transform);
            Image star = Picture("Star", panel.transform, "UI/icon_star");
            star.color = Hex(0xFFB81C);
            Place(star.rectTransform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(50, 50));
            TMP_Text level = Label("ReputationLevel", panel.transform, "Quán Mới Mở", 34, Ink);
            level.rectTransform.anchorMin = Vector2.zero;
            level.rectTransform.anchorMax = new Vector2(0.46f, 1);
            level.rectTransform.offsetMin = new Vector2(88, 6);
            level.rectTransform.offsetMax = new Vector2(0, -6);
            level.alignment = TextAlignmentOptions.Left;
            level.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(level, 24, 34);
            RectTransform bar = ProgressBar("ReputationProgress", panel.transform, out RectTransform track);
            track.anchorMin = new Vector2(0.48f, 0);
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(0, 13);
            track.offsetMax = new Vector2(-24, -13);
            TMP_Text points = Label("ReputationPoints", track, "0/50", 30, Ink);
            Stretch(points.rectTransform);

            // Over the empty right end of the customer's name line. A child of that area, so it is drawn
            // above the speech bubble but below every window.
            Image note = Panel("ReputationNote", customerArea, Green);
            Place(note.rectTransform, new Vector2(1, 0), new Vector2(-236, 344), new Vector2(460, 62));
            note.pixelsPerUnitMultiplier = 1.5f;
            var group = note.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            TMP_Text text = Label("ReputationNoteText", note.transform, "+5 danh tiếng", 32, Color.white);
            Stretch(text.rectTransform, 18, 4, 18, 4);
            AutoSize(text, 22, 32);

            var ui = row.gameObject.AddComponent<ReputationBarUI>();
            Wiring.Set(ui, ("reputation", systems.GetComponentInChildren<ReputationManager>()), ("quality", data.Quality),
                ("details", details), ("button", button), ("star", star.transform), ("levelText", level), ("bar", bar),
                ("pointsText", points), ("note", group), ("noteBackground", note), ("noteText", text));
        }

        private static ReputationDetailsUI BuildReputationDetails(RectTransform canvas, GameObject systems,
            CookingInteractionManager interaction, PrototypeDataBuilder.PrototypeData data)
        {
            RectTransform backdrop = Screen("ReputationDetails", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("Details", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1760));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text title = Label("DetailsTitle", window.transform, "Danh tiếng của quán", 58, Red);
            Place(title.rectTransform, top, new Vector2(0, -68), new Vector2(880, 80));
            TMP_Text level = Label("DetailsLevel", window.transform, "Cấp 1: Quán Mới Mở", 46, Ink);
            Place(level.rectTransform, top, new Vector2(0, -140), new Vector2(880, 62));
            AutoSize(level, 32, 46);
            RectTransform bar = ProgressBar("DetailsProgress", window.transform, out RectTransform track);
            Place(track, top, new Vector2(-70, -206), new Vector2(740, 52));
            TMP_Text points = Label("DetailsPoints", track, "0/50", 36, Ink);
            Stretch(points.rectTransform);
            TMP_Text percent = Label("DetailsPercent", window.transform, "0%", 40, Orange);
            Place(percent.rectTransform, top, new Vector2(385, -206), new Vector2(140, 52));
            AutoSize(percent, 26, 40);
            TMP_Text next = Label("DetailsNext", window.transform, "Còn 50 điểm nữa", 34, Ink);
            Place(next.rectTransform, top, new Vector2(0, -262), new Vector2(900, 48));
            AutoSize(next, 24, 34);

            RectTransform list = Rect("Levels", window.transform);
            Stretch(list, 36, 200, 36, 300);
            var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
            Configure(column, 12, new RectOffset());
            var rows = new Object[data.Reputation.Levels.Count];
            for (int i = 0; i < rows.Length; i++) rows[i] = BuildReputationLevelRow(list, i + 1);

            Button close = LabelledButton("CloseReputationButton", window.transform, Orange, "Quay lại", null);
            Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(600, 132));

            var ui = host.gameObject.AddComponent<ReputationDetailsUI>();
            Wiring.Set(ui, ("reputation", systems.GetComponentInChildren<ReputationManager>()),
                ("rewards", systems.GetComponentInChildren<ReputationRewardManager>()), ("interaction", interaction),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("levelText", level), ("pointsText", points),
                ("bar", bar), ("percentText", percent), ("nextText", next), ("closeButton", close));
            Wiring.SetList(ui, "rows", rows);
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        private static ReputationLevelRowUI BuildReputationLevelRow(Transform parent, int number)
        {
            Image card = Panel("Level" + number, parent, Color.white);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 200;
            element.flexibleHeight = 1;
            var group = card.gameObject.AddComponent<CanvasGroup>();

            Image badge = Picture("Badge", card.transform, "UI/circle");
            badge.color = Orange;
            Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(78, 0), new Vector2(100, 100));
            TMP_Text digit = Label("Number", badge.transform, number.ToString(), 54, Color.white);
            Stretch(digit.rectTransform);

            TMP_Text Line(string name, float from, float to, float size, Color color, float right = 24)
            {
                TMP_Text text = Label(name, card.transform, "…", size, color);
                text.rectTransform.anchorMin = new Vector2(0, to);
                text.rectTransform.anchorMax = new Vector2(1, from);
                text.rectTransform.offsetMin = new Vector2(148, 0);
                text.rectTransform.offsetMax = new Vector2(-right, 0);
                text.alignment = TextAlignmentOptions.Left;
                AutoSize(text, 22, size);
                return text;
            }
            TMP_Text title = Line("LevelName", 0.95f, 0.7f, 40, Ink, 390);
            TMP_Text points = Line("LevelPoints", 0.95f, 0.7f, 32, Orange, 96);
            points.alignment = TextAlignmentOptions.Right;
            TMP_Text description = Line("LevelDescription", 0.7f, 0.4f, 30, Ink);
            TMP_Text reward = Line("LevelReward", 0.4f, 0.06f, 30, Green);
            Image locked = Picture("Lock", card.transform, "UI/icon_lock");
            Place(locked.rectTransform, Vector2.one, new Vector2(-54, -40), new Vector2(56, 56));
            Image done = Picture("Done", card.transform, "UI/circle");
            done.color = Green;
            Place(done.rectTransform, Vector2.one, new Vector2(-54, -40), new Vector2(52, 52));
            Stretch(Picture("Icon", done.transform, "UI/icon_check").rectTransform, 9, 9, 9, 9);

            var ui = card.gameObject.AddComponent<ReputationLevelRowUI>();
            Wiring.Set(ui, ("group", group), ("background", card), ("badge", badge), ("numberText", digit), ("nameText", title),
                ("pointsText", points), ("descriptionText", description), ("rewardText", reward),
                ("lockIcon", locked.gameObject), ("checkIcon", done.gameObject));
            return ui;
        }

        private static void BuildReputationLevelUp(RectTransform canvas, GameManager game, GameObject systems,
            CookingInteractionManager interaction)
        {
            RectTransform backdrop = Screen("ReputationLevelUp", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("LevelUp", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(960, 1560));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text title = Label("LevelUpTitle", window.transform, "Quán lên cấp!", 72, Red);
            Place(title.rectTransform, top, new Vector2(0, -92), new Vector2(860, 100));
            TMP_Text message = Label("LevelUpMessage", window.transform, "Quán bắt đầu được nhiều người biết tới!", 40, Ink);
            Place(message.rectTransform, top, new Vector2(0, -176), new Vector2(860, 64));
            AutoSize(message, 28, 40);

            Image glow = Picture("Glow", window.transform, "UI/glow");
            glow.color = new Color(1f, 0.83f, 0.25f, 0.8f);
            Place(glow.rectTransform, top, new Vector2(0, -420), new Vector2(620, 460));
            Image customer = Picture("LevelUpCustomer", window.transform, "Characters/customer_office_happy");
            customer.preserveAspect = true;
            // Hops from the ground, not from the middle.
            customer.rectTransform.pivot = new Vector2(0.5f, 0);
            Place(customer.rectTransform, top, new Vector2(-120, -600), new Vector2(310, 370));
            Image star = Picture("LevelUpStar", window.transform, "UI/icon_star");
            star.color = Hex(0xFFB81C);
            Place(star.rectTransform, top, new Vector2(170, -410), new Vector2(230, 230));

            TMP_Text old = Label("OldLevel", window.transform, "Từ Quán Mới Mở", 38, new Color(0.36f, 0.2f, 0.12f, 0.75f));
            Place(old.rectTransform, top, new Vector2(0, -646), new Vector2(860, 56));
            TMP_Text now = Label("NewLevel", window.transform, "Quán Được Chú Ý", 74, Orange);
            Place(now.rectTransform, top, new Vector2(0, -722), new Vector2(880, 100));
            AutoSize(now, 48, 74);
            RectTransform bar = ProgressBar("LevelUpProgress", window.transform, out RectTransform track);
            Place(track, top, new Vector2(0, -816), new Vector2(800, 54));
            TMP_Text points = Label("LevelUpPoints", track, "Danh tiếng: 50/150", 36, Ink);
            Stretch(points.rectTransform);

            Image panel = Panel("LevelUpRewards", window.transform, Color.white);
            Place(panel.rectTransform, top, new Vector2(0, -1080), new Vector2(860, 410));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            TMP_Text caption = Label("Caption", panel.transform, "Phần thưởng", 44, Green);
            TopStrip(caption.rectTransform, 20, 58);
            TMP_Text rewards = Label("LevelUpRewardText", panel.transform, "…", 38, Ink);
            Stretch(rewards.rectTransform, 40, 20, 34, 88);
            rewards.alignment = TextAlignmentOptions.TopLeft;
            AutoSize(rewards, 24, 38);

            Button next = LabelledButton("LevelUpContinueButton", window.transform, Green, "Tiếp tục", null);
            Place((RectTransform)next.transform, new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(620, 146));

            var ui = host.gameObject.AddComponent<ReputationLevelUpUI>();
            Wiring.Set(ui, ("game", game), ("reputation", systems.GetComponentInChildren<ReputationManager>()),
                ("interaction", interaction), ("root", backdrop.gameObject), ("window", window.rectTransform), ("star", star.transform),
                ("customer", customer), ("messageText", message), ("oldLevelText", old), ("newLevelText", now),
                ("pointsText", points), ("bar", bar), ("rewardGroup", group), ("rewardText", rewards), ("continueButton", next));
            backdrop.gameObject.SetActive(false);
        }
    }
}
