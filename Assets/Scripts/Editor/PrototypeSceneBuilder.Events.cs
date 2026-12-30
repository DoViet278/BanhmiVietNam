using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the daily events: the systems, the announcement, the event screen and the line in the kitchen.</summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Must run after the regular customers were added.</summary>
        private static void AddEventSystems(GameObject systems, OrderManager orders, GameManager game, PrototypeDataBuilder.PrototypeData data)
        {
            var effects = AddSystem<DailyEventEffects>(systems);
            Wiring.Set(effects, "config", data.Events);
            var reputation = systems.GetComponentInChildren<ReputationManager>();
            var visits = systems.GetComponentInChildren<CustomerVisitPlanner>();
            var events = AddSystem<DailyEventManager>(systems);
            Wiring.Set(events, ("config", data.Events), ("effects", effects), ("orders", orders), ("reputation", reputation),
                ("upgrades", systems.GetComponentInChildren<ShopUpgradeManager>()),
                ("progression", systems.GetComponentInChildren<BusinessProgressionManager>()),
                ("recipes", systems.GetComponentInChildren<RecipeUnlockManager>()), ("visits", visits),
                ("rewards", systems.GetComponentInChildren<MissionRewardManager>()));
            Wiring.Set(game, ("events", events), ("eventEffects", effects));
            Wiring.Set(reputation, "events", effects);
            Wiring.Set(visits, "events", effects);
            Wiring.Set(systems.GetComponentInChildren<IngredientShopManager>(), "events", effects);
            Wiring.Set(systems.GetComponentInChildren<DailyMissionManager>(), "events", effects);
        }

        private static EventCardUI BuildEventCardPrefab()
        {
            const float height = 440;
            Image card = Panel("EventCard", null, Color.white);
            card.rectTransform.sizeDelta = new Vector2(900, height);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;

            Image frame = Panel("PictureFrame", card.transform, Hex(0xFFE9B8));
            Place(frame.rectTransform, new Vector2(0, 1), new Vector2(132, -130), new Vector2(212, 212));
            Image picture = Picture("Picture", frame.transform, "Events/event_busy_street");
            picture.preserveAspect = true;
            Stretch(picture.rectTransform, 8, 8, 8, 8);

            TMP_Text Line(string name, float left, float top, Vector2 size, float font, Color color, TextAlignmentOptions alignment)
            {
                TMP_Text text = Label(name, card.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(left + size.x / 2, -top - size.y / 2), size);
                text.alignment = alignment;
                AutoSize(text, 22, font);
                return text;
            }
            TMP_Text title = Line("EventName", 258, 20, new Vector2(618, 58), 44, Red, TextAlignmentOptions.Left);
            TMP_Text time = Line("EventTime", 258, 78, new Vector2(376, 44), 31, Orange, TextAlignmentOptions.Left);
            TMP_Text status = Line("EventStatus", 640, 78, new Vector2(236, 44), 29, Green, TextAlignmentOptions.Right);
            TMP_Text description = Line("EventDescription", 258, 126, new Vector2(618, 114), 32, Ink, TextAlignmentOptions.TopLeft);
            TMP_Text effects = Line("EventEffects", 34, 246, new Vector2(832, 118), 32, Green, TextAlignmentOptions.Left);
            RectTransform bar = ProgressBar("EventProgress", card.transform, out RectTransform track);
            track.anchorMin = Vector2.zero;
            track.anchorMax = new Vector2(1, 0);
            track.offsetMin = new Vector2(30, 24);
            track.offsetMax = new Vector2(-30, 74);
            TMP_Text goal = Label("EventObjective", track, "…", 29, Ink);
            Stretch(goal.rectTransform, 16, 2, 16, 2);
            AutoSize(goal, 20, 29);

            var ui = card.gameObject.AddComponent<EventCardUI>();
            Wiring.Set(ui, ("pictureImage", picture), ("nameText", title), ("timeText", time), ("statusText", status),
                ("descriptionText", description), ("effectsText", effects), ("objectiveRoot", track.gameObject), ("bar", bar),
                ("objectiveText", goal), ("layout", element));
            return SavePrefab(card.gameObject, "UI/EventCard").GetComponent<EventCardUI>();
        }

        private static ScrollRect BuildEventList(string name, Transform window, float bottom, float top, DailyEventManager events,
            EventCardUI cardPrefab, out EventCardListUI cards)
        {
            RectTransform area = Rect(name, window);
            Stretch(area, 40, bottom, 40, top);
            Image viewport = Solid("Viewport", area, new Color(1, 1, 1, 0));
            viewport.raycastTarget = true;
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform list = Rect("List", viewport.transform);
            list.anchorMin = new Vector2(0, 1);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1);
            list.sizeDelta = Vector2.zero;
            Configure(list.gameObject.AddComponent<VerticalLayoutGroup>(), 18, new RectOffset(0, 0, 0, 10));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport.rectTransform;
            scroll.content = list;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            cards = list.gameObject.AddComponent<EventCardListUI>();
            Wiring.Set(cards, ("events", events), ("cardPrefab", cardPrefab));
            return scroll;
        }

        private static DailyEventsUI BuildEventScreen(RectTransform canvas, DailyEventManager events, CookingInteractionManager interaction,
            EventCardUI cardPrefab)
        {
            RectTransform backdrop = Screen("DailyEvents", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("EventWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1770));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);
            TMP_Text title = Label("EventsTitle", window.transform, "Sự kiện", 62, Red);
            Place(title.rectTransform, top, new Vector2(0, -72), new Vector2(880, 84));
            TMP_Text day = Label("EventsDay", window.transform, "Ngày 1", 40, Orange);
            Place(day.rectTransform, top, new Vector2(0, -138), new Vector2(880, 54));

            ScrollRect scroll = BuildEventList("Events", window.transform, 186, 184, events, cardPrefab, out EventCardListUI cards);
            TMP_Text empty = Label("NoEvents", scroll.content, "Hôm nay không có sự kiện nào.\nCứ bán như mọi ngày nha!", 38, Ink);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 150;
            TMP_Text caption = Label("HistoryCaption", scroll.content, "Đã qua", 42, Green);
            caption.gameObject.AddComponent<LayoutElement>().preferredHeight = 66;
            TMP_Text history = Label("EventHistory", scroll.content, "…", 32, Ink);
            history.alignment = TextAlignmentOptions.TopLeft;
            history.margin = new Vector4(16, 0, 16, 0);

            Button close = LabelledButton("CloseEventsButton", window.transform, Orange, "Quay lại", null);
            Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(620, 132));
            var ui = host.gameObject.AddComponent<DailyEventsUI>();
            Wiring.Set(ui, ("events", events), ("interaction", interaction), ("root", backdrop.gameObject), ("window", window.rectTransform),
                ("dayText", day), ("scroll", scroll), ("cards", cards), ("emptyText", empty.gameObject), ("historyRoot", caption.gameObject),
                ("historyText", history), ("closeButton", close));
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        /// <summary>The announcement gets its reference to the tutorial later, because that is built last.</summary>
        private static void BuildEvents(RectTransform canvas, GameObject systems, GameManager game, CookingInteractionManager interaction)
        {
            var events = systems.GetComponentInChildren<DailyEventManager>();
            EventCardUI cardPrefab = BuildEventCardPrefab();
            BuildEventScreen(canvas, events, interaction, cardPrefab);

            RectTransform backdrop = Screen("EventAnnouncement", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("AnnouncementWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1270));
            Outline(window.transform);
            TMP_Text title = Label("AnnouncementTitle", window.transform, "Sự kiện hôm nay", 62, Red);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(880, 88));
            BuildEventList("NewEvents", window.transform, 190, 140, events, cardPrefab, out EventCardListUI cards);
            Button next = LabelledButton("EventContinueButton", window.transform, Green, "Tiếp tục", null);
            Place((RectTransform)next.transform, new Vector2(0.5f, 0), new Vector2(0, 106), new Vector2(620, 132));
            var ui = host.gameObject.AddComponent<EventAnnouncementUI>();
            Wiring.Set(ui, ("events", events), ("game", game), ("levelUp", canvas.GetComponentInChildren<ReputationLevelUpUI>(true)),
                ("newRecipe", canvas.GetComponentInChildren<RecipeUnlockedUI>(true)), ("interaction", interaction),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("cards", cards), ("titleText", title), ("continueButton", next));
            backdrop.gameObject.SetActive(false);
        }

        private static void BuildEventIndicator(RectTransform layout, RectTransform row, GameObject systems, DailyEventsUI screen)
        {
            Button button = MakeButton("EventButton", row, Hex(0xFFE9B8));
            var background = (Image)button.targetGraphic;
            background.sprite = Sprite("UI/panel_round");
            background.pixelsPerUnitMultiplier = 1.5f;
            // The row is low, so the gaps around it are part of the button.
            background.raycastPadding = new Vector4(0, -6, 0, -6);
            Stretch((RectTransform)button.transform);
            Outline(button.transform);
            Image icon = Picture("Icon", button.transform, "UI/icon_event");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(52, 52));
            TMP_Text title = Label("EventIndicatorName", button.transform, "…", 32, Ink);
            Stretch(title.rectTransform, 86, 6, 0, 6);
            title.rectTransform.anchorMax = new Vector2(0.52f, 1);
            title.rectTransform.offsetMax = new Vector2(0, -6);
            title.alignment = TextAlignmentOptions.Left;
            TMP_Text effect = Label("EventIndicatorEffect", button.transform, "…", 28, Green);
            Stretch(effect.rectTransform, 12, 6, 26, 6);
            effect.rectTransform.anchorMin = new Vector2(0.52f, 0);
            effect.alignment = TextAlignmentOptions.Right;
            foreach (TMP_Text text in new[] { title, effect })
            {
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                AutoSize(text, 18, text.fontSize);
            }
            var ui = layout.gameObject.AddComponent<EventIndicatorUI>();
            Wiring.Set(ui, ("events", systems.GetComponentInChildren<DailyEventManager>()), ("screen", screen), ("row", row.gameObject),
                ("button", button), ("iconImage", icon), ("nameText", title), ("effectText", effect), ("calmIcon", Sprite("UI/icon_event")));
            row.gameObject.SetActive(false);
        }
    }
}
