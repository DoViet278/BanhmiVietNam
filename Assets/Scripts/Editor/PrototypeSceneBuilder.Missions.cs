using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the daily missions: the systems, their screen, the buttons that open it and the notice.</summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Must run after the upgrades were added.</summary>
        private static void AddMissionSystems(GameObject systems, GameManager game, PrototypeDataBuilder.PrototypeData data)
        {
            var reputation = systems.GetComponentInChildren<ReputationManager>();
            var rewards = AddSystem<MissionRewardManager>(systems);
            Wiring.Set(rewards, ("accounts", systems.GetComponentInChildren<DailyReportManager>()), ("reputation", reputation),
                ("inventory", systems.GetComponentInChildren<InventoryManager>()));
            var missions = AddSystem<DailyMissionManager>(systems);
            Wiring.Set(missions, ("config", data.Missions), ("game", game), ("progress", systems.GetComponentInChildren<GameProgress>()),
                ("orders", systems.GetComponentInChildren<OrderManager>()), ("money", systems.GetComponentInChildren<MoneyManager>()),
                ("reputation", reputation), ("progression", systems.GetComponentInChildren<BusinessProgressionManager>()),
                ("upgrades", systems.GetComponentInChildren<ShopUpgradeManager>()), ("rewards", rewards));
        }

        private static void ConnectMissionButton(Button button, DailyMissionManager missions, DailyMissionsUI screen, Vector2 badgePosition)
        {
            Image badge = Picture("MissionRewardsBadge", button.transform, "UI/circle");
            badge.color = Red;
            Place(badge.rectTransform, Vector2.one, badgePosition, new Vector2(44, 44));
            TMP_Text count = Label("Count", badge.transform, "0", 28, Color.white);
            Stretch(count.rectTransform);
            var ui = button.gameObject.AddComponent<MissionButtonUI>();
            Wiring.Set(ui, ("missions", missions), ("screen", screen), ("button", button), ("badge", badge.gameObject), ("countText", count));
        }

        /// <summary>In the kitchen and in the shop next to the recipe book, and on the report of the day.</summary>
        private static void BuildMissionButtons(RectTransform reputationRow, RectTransform canvas, DailyMissionManager missions,
            DailyMissionsUI screen)
        {
            ((RectTransform)reputationRow.Find("ReputationButton")).offsetMax = new Vector2(-250, 0);
            Button kitchen = MakeButton("MissionsButton", reputationRow, Green);
            var rect = (RectTransform)kitchen.transform;
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-240, -10);
            rect.offsetMax = new Vector2(-124, 4);
            ((Image)kitchen.targetGraphic).raycastPadding = new Vector4(-4, -22, -4, -4);
            Place(Picture("Icon", kitchen.transform, "UI/icon_mission").rectTransform, Middle, new Vector2(0, 5), new Vector2(58, 58));
            ConnectMissionButton(kitchen, missions, screen, new Vector2(-10, -8));

            Transform header = canvas.Find("Shop/Window/SafeArea/Content/Header");
            Stretch((RectTransform)header.Find("ShopTitle"), 8, 0, 674, 0);
            Button market = MakeButton("ShopMissionsButton", header, Green);
            Place((RectTransform)market.transform, new Vector2(1, 0.5f), new Vector2(-602, 0), new Vector2(116, 112));
            Place(Picture("Icon", market.transform, "UI/icon_mission").rectTransform, Middle, new Vector2(0, 5), new Vector2(76, 76));
            ConnectMissionButton(market, missions, screen, new Vector2(-10, -10));
            // Messages of the shop stay on top.
            header.Find("ShopToast").SetAsLastSibling();

            Transform report = canvas.Find("DailyReport/Window/SafeArea/Content/Report");
            var title = report.Find("ReportTitle").GetComponent<TMP_Text>();
            title.rectTransform.sizeDelta = new Vector2(620, 100);
            AutoSize(title, 44, 72);
            Button evening = MakeButton("ReportMissionsButton", report, Green);
            Place((RectTransform)evening.transform, Vector2.one, new Vector2(-104, -96), new Vector2(120, 116));
            Place(Picture("Icon", evening.transform, "UI/icon_mission").rectTransform, Middle, new Vector2(0, 5), new Vector2(78, 78));
            ConnectMissionButton(evening, missions, screen, new Vector2(-10, -10));
        }

        private static DailyMissionsUI BuildMissions(RectTransform canvas, GameObject systems, CookingInteractionManager interaction)
        {
            var missions = systems.GetComponentInChildren<DailyMissionManager>();
            RectTransform backdrop = Screen("DailyMissions", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("MissionWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1770));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text title = Label("MissionsTitle", window.transform, "Nhiệm vụ hôm nay", 62, Red);
            Place(title.rectTransform, top, new Vector2(0, -72), new Vector2(880, 84));
            TMP_Text day = Label("MissionsDay", window.transform, "Ngày 1", 40, Orange);
            Place(day.rectTransform, top, new Vector2(0, -138), new Vector2(880, 54));
            RectTransform bar = ProgressBar("MissionsProgress", window.transform, out RectTransform track);
            Place(track, top, new Vector2(0, -204), new Vector2(880, 56));
            bar.GetComponent<Image>().color = Hex(0x8FCB6B);
            TMP_Text summary = Label("MissionsSummary", track, "Đã xong 0/3 nhiệm vụ", 34, Ink);
            Stretch(summary.rectTransform, 20, 2, 20, 2);
            AutoSize(summary, 24, 34);
            Image note = Panel("MissionRewardsNote", window.transform, Hex(0xFFE07A));
            note.pixelsPerUnitMultiplier = 1.5f;
            Place(note.rectTransform, top, new Vector2(0, -274), new Vector2(720, 62));
            TMP_Text noteText = Label("MissionRewardsText", note.transform, "1 phần thưởng đang chờ bạn nhận", 32, Ink);
            Stretch(noteText.rectTransform, 24, 4, 24, 4);
            AutoSize(noteText, 22, 32);

            RectTransform area = Rect("Missions", window.transform);
            Stretch(area, 30, 186, 30, 322);
            Image viewport = Solid("Viewport", area, new Color(1, 1, 1, 0));
            viewport.raycastTarget = true;
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform list = Rect("List", viewport.transform);
            list.anchorMin = new Vector2(0, 1);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1);
            list.sizeDelta = Vector2.zero;
            Configure(list.gameObject.AddComponent<VerticalLayoutGroup>(), 16, new RectOffset(0, 0, 0, 10));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport.rectTransform;
            scroll.content = list;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            TMP_Text empty = Label("NoMissions", area, "Hôm nay hết nhiệm vụ rồi.\nSáng mai sẽ có nhiệm vụ mới!", 40, Ink);
            Place(empty.rectTransform, Middle, new Vector2(0, 160), new Vector2(820, 200));

            Button close = LabelledButton("CloseMissionsButton", window.transform, Orange, "Quay lại", null);
            Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(620, 132));
            RectTransform toastArea = Rect("ToastArea", window.transform);
            Stretch(toastArea);
            ToastUI toast = BuildToast(toastArea);
            toast.name = "MissionToast";
            ((RectTransform)toast.transform).anchoredPosition = new Vector2(0, -85);

            var ui = host.gameObject.AddComponent<DailyMissionsUI>();
            Wiring.Set(ui, ("missions", missions), ("progress", systems.GetComponentInChildren<GameProgress>()), ("interaction", interaction),
                ("toast", toast), ("root", backdrop.gameObject), ("window", window.rectTransform), ("dayText", day), ("bar", bar),
                ("summaryText", summary), ("rewardNote", note.gameObject), ("rewardNoteText", noteText), ("scroll", scroll),
                ("cardPrefab", BuildMissionCardPrefab()), ("emptyText", empty.gameObject), ("closeButton", close));
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        private static MissionCardUI BuildMissionCardPrefab()
        {
            Image card = Panel("MissionCard", null, Color.white);
            card.rectTransform.sizeDelta = new Vector2(940, 318);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 318;
            element.preferredHeight = 318;

            Image icon = Picture("Icon", card.transform, "Missions/mission_orders");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 1), new Vector2(110, -106), new Vector2(160, 160));
            Image mark = Picture("CompletedMark", card.transform, "UI/circle");
            mark.color = Green;
            Place(mark.rectTransform, new Vector2(0, 1), new Vector2(172, -166), new Vector2(64, 64));
            Place(Picture("Check", mark.transform, "UI/icon_check").rectTransform, Middle, Vector2.zero, new Vector2(42, 42));
            Image level = Panel("Difficulty", card.transform, Green);
            level.pixelsPerUnitMultiplier = 2f;
            Place(level.rectTransform, new Vector2(0, 1), new Vector2(110, -252), new Vector2(148, 54));
            TMP_Text levelText = Label("DifficultyText", level.transform, "Dễ", 32, Color.white);
            Stretch(levelText.rectTransform);

            TMP_Text Line(string name, float left, float top, Vector2 size, float font, Color color, TextAlignmentOptions alignment)
            {
                TMP_Text text = Label(name, card.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(left + size.x / 2, -top - size.y / 2), size);
                text.alignment = alignment;
                AutoSize(text, 20, font);
                return text;
            }
            TMP_Text title = Line("MissionName", 214, 20, new Vector2(450, 54), 42, Ink, TextAlignmentOptions.Left);
            TMP_Text status = Line("MissionStatus", 672, 20, new Vector2(242, 54), 32, Orange, TextAlignmentOptions.Right);
            TMP_Text description = Line("MissionDescription", 214, 76, new Vector2(700, 50), 32, Ink, TextAlignmentOptions.Left);
            RectTransform bar = ProgressBar("MissionProgress", card.transform, out RectTransform track);
            Place(track, new Vector2(0, 1), new Vector2(564, -162), new Vector2(700, 50));
            TMP_Text progress = Label("MissionProgressText", track, "0/3", 30, Ink);
            Stretch(progress.rectTransform, 14, 2, 14, 2);
            AutoSize(progress, 18, 30);

            Image rewardBack = Panel("Reward", card.transform, Hex(0xFAE6D2));
            rewardBack.pixelsPerUnitMultiplier = 1.5f;
            Place(rewardBack.rectTransform, new Vector2(0, 1), new Vector2(434, -250), new Vector2(440, 88));
            var row = rewardBack.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(row, 14, new RectOffset(16, 12, 10, 10));
            row.childAlignment = TextAnchor.MiddleLeft;
            MissionRewardUI reward = rewardBack.gameObject.AddComponent<MissionRewardUI>();
            var slots = new (GameObject root, Image icon, TMP_Text amount)[3];
            for (int i = 0; i < slots.Length; i++)
            {
                RectTransform slot = Rect("RewardSlot" + i, rewardBack.transform);
                var group = slot.gameObject.AddComponent<HorizontalLayoutGroup>();
                Configure(group, 8, new RectOffset());
                Image picture = Picture("Icon", slot, "UI/icon_coin");
                picture.preserveAspect = true;
                Element(picture, 46, 0);
                TMP_Text amount = Label("Amount", slot, "0đ", 34, Ink);
                amount.textWrappingMode = TextWrappingModes.NoWrap;
                amount.alignment = TextAlignmentOptions.Left;
                slots[i] = (slot.gameObject, picture, amount);
            }
            Wiring.Set(reward, ("moneyIcon", Sprite("UI/icon_coin")), ("reputationIcon", Sprite("UI/icon_star")));
            PrototypeQualityBuilder.Fill(reward, "slots", slots, (item, slot) =>
            {
                item.FindPropertyRelative("root").objectReferenceValue = slot.root;
                item.FindPropertyRelative("icon").objectReferenceValue = slot.icon;
                item.FindPropertyRelative("amount").objectReferenceValue = slot.amount;
            });
            Button claim = LabelledButton("ClaimButton", card.transform, Green, "Nhận", null);
            Place((RectTransform)claim.transform, new Vector2(1, 0), new Vector2(-150, 70), new Vector2(248, 104));
            TMP_Text claimLabel = claim.GetComponentInChildren<TMP_Text>();
            AutoSize(claimLabel, 26, 42);

            var ui = card.gameObject.AddComponent<MissionCardUI>();
            Wiring.Set(ui, ("background", card), ("iconImage", icon), ("nameText", title), ("descriptionText", description),
                ("difficultyBackground", level), ("difficultyText", levelText), ("bar", bar), ("barImage", bar.GetComponent<Image>()),
                ("progressText", progress), ("statusText", status), ("completedMark", mark.gameObject), ("reward", reward),
                ("rewardBackground", rewardBack), ("claimButton", claim), ("claimLabel", claimLabel));
            return SavePrefab(card.gameObject, "UI/MissionCard").GetComponent<MissionCardUI>();
        }

        /// <summary>One sign for the news of the missions and of the regular customers.</summary>
        private static void BuildNotices(RectTransform canvas, GameObject systems)
        {
            RectTransform host = Rect("MissionNotice", canvas);
            Stretch(host);
            // Above the result of an order, but below the windows the player opens to read something.
            host.SetSiblingIndex(canvas.Find("QualityResult").GetSiblingIndex() + 1);
            host.gameObject.AddComponent<SafeAreaFitter>();
            var group = host.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Image panel = Panel("NoticePanel", host, Hex(0xE6F5D8));
            Place(panel.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -84), new Vector2(760, 136));
            Outline(panel.transform);
            Image icon = Picture("Icon", panel.transform, "Missions/mission_orders");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(84, 0), new Vector2(104, 104));
            TMP_Text caption = Label("NoticeCaption", panel.transform, "…", 32, Green);
            Stretch(caption.rectTransform, 154, 70, 24, 14);
            caption.alignment = TextAlignmentOptions.Left;
            AutoSize(caption, 22, 32);
            TMP_Text title = Label("NoticeName", panel.transform, "…", 42, Ink);
            Stretch(title.rectTransform, 154, 14, 24, 64);
            title.alignment = TextAlignmentOptions.Left;
            AutoSize(title, 26, 42);
            var banner = host.gameObject.AddComponent<NoticeBannerUI>();
            Wiring.Set(banner, ("group", group), ("panel", panel.rectTransform), ("iconImage", icon), ("captionText", caption), ("nameText", title));
            Wiring.Set(host.gameObject.AddComponent<MissionNoticeUI>(),
                ("missions", systems.GetComponentInChildren<DailyMissionManager>()), ("banner", banner));
            Wiring.Set(host.gameObject.AddComponent<CustomerNoticeUI>(),
                ("regulars", systems.GetComponentInChildren<RegularCustomerManager>()), ("banner", banner));
            Wiring.Set(host.gameObject.AddComponent<EventNoticeUI>(),
                ("events", systems.GetComponentInChildren<DailyEventManager>()), ("banner", banner));
        }
    }
}
