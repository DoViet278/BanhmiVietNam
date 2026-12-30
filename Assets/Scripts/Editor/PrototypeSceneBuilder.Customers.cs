using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the regular customers: the systems, the customer book, its buttons and the notices.</summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Must run after the missions were added, because their reward system pays the gifts too.</summary>
        private static void AddCustomerSystems(GameObject systems, OrderManager orders, GameManager game, PrototypeDataBuilder.PrototypeData data)
        {
            var progress = systems.GetComponentInChildren<GameProgress>();
            var regulars = AddSystem<RegularCustomerManager>(systems);
            Wiring.Set(regulars, ("config", data.Customers), ("orders", orders), ("progress", progress),
                ("rewards", systems.GetComponentInChildren<MissionRewardManager>()));
            var visits = AddSystem<CustomerVisitPlanner>(systems);
            Wiring.Set(visits, ("config", data.Customers), ("game", game), ("progress", progress), ("regulars", regulars),
                ("progression", systems.GetComponentInChildren<BusinessProgressionManager>()),
                ("reputationRewards", systems.GetComponentInChildren<ReputationRewardManager>()));
            Wiring.Set(orders, "visits", visits);
            Wiring.Set(game, ("regulars", regulars), ("visits", visits));
        }

        /// <summary>In the kitchen next to the missions, and on the report of the day.</summary>
        private static void BuildCustomerBookButtons(RectTransform reputationRow, RectTransform canvas, CustomerBookUI book)
        {
            void Connect(Button button, float iconSize)
            {
                Place(Picture("Icon", button.transform, "UI/icon_regulars").rectTransform, Middle, new Vector2(0, 5), new Vector2(iconSize, iconSize));
                Wiring.Set(button.gameObject.AddComponent<CustomerBookButtonUI>(), ("book", book), ("button", button));
            }

            ((RectTransform)reputationRow.Find("ReputationButton")).offsetMax = new Vector2(-374, 0);
            Button kitchen = MakeButton("CustomerBookButton", reputationRow, Hex(0xE77F93));
            var rect = (RectTransform)kitchen.transform;
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-364, -10);
            rect.offsetMax = new Vector2(-248, 4);
            ((Image)kitchen.targetGraphic).raycastPadding = new Vector4(-4, -22, -4, -4);
            Connect(kitchen, 60);

            Transform report = canvas.Find("DailyReport/Window/SafeArea/Content/Report");
            Button evening = MakeButton("ReportCustomerBookButton", report, Hex(0xE77F93));
            Place((RectTransform)evening.transform, new Vector2(0, 1), new Vector2(104, -96), new Vector2(120, 116));
            Connect(evening, 80);
        }

        private static CustomerBookUI BuildCustomerBook(RectTransform canvas, GameObject systems, CookingInteractionManager interaction)
        {
            RectTransform backdrop = Screen("CustomerBook", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("CustomerBookWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1770));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            RectTransform listView = Rect("CustomerListView", window.transform);
            Stretch(listView);
            TMP_Text title = Label("CustomerBookTitle", listView, "Sổ khách quen", 62, Red);
            Place(title.rectTransform, top, new Vector2(0, -72), new Vector2(880, 84));
            TMP_Text count = Label("CustomerBookCount", listView, "Đã gặp 0/6 người", 38, Orange);
            Place(count.rectTransform, top, new Vector2(0, -140), new Vector2(880, 54));
            AutoSize(count, 26, 38);

            RectTransform tabRow = Rect("Tabs", listView);
            Place(tabRow, top, new Vector2(0, -226), new Vector2(940, 100));
            Configure(tabRow.gameObject.AddComponent<HorizontalLayoutGroup>(), 12, new RectOffset());
            string[] ids = { "All", "New", "Regular", "Loyal" };
            string[] names = { "Tất cả", "Mới quen", "Khách quen", "Khách ruột" };
            var tabs = new Object[ids.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                Button tab = LabelledButton("CustomerTab_" + ids[i], tabRow, Orange, names[i], null);
                AutoSize(tab.GetComponentInChildren<TMP_Text>(), 24, 36);
                Element(tab, 226, 0);
                tabs[i] = tab;
            }

            RectTransform area = Rect("Customers", listView);
            Stretch(area, 30, 180, 30, 294);
            Image viewport = Solid("Viewport", area, new Color(1, 1, 1, 0));
            viewport.raycastTarget = true;
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform list = Rect("List", viewport.transform);
            list.anchorMin = new Vector2(0, 1);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1);
            list.sizeDelta = Vector2.zero;
            Configure(list.gameObject.AddComponent<VerticalLayoutGroup>(), 14, new RectOffset(0, 0, 0, 10));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport.rectTransform;
            scroll.content = list;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            TMP_Text empty = Label("NoCustomers", area, "Chưa có ai ở đây.\nPhục vụ thật ngon để khách thân hơn nhé!", 40, Ink);
            Place(empty.rectTransform, Middle, new Vector2(0, 160), new Vector2(820, 200));

            CustomerPageUI page = BuildCustomerPage(window.transform);
            Button back = LabelledButton("CustomerBookBackButton", window.transform, Orange, "Đóng sổ", null);
            Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0, 102), new Vector2(620, 132));

            var ui = host.gameObject.AddComponent<CustomerBookUI>();
            Wiring.Set(ui, ("regulars", systems.GetComponentInChildren<RegularCustomerManager>()),
                ("progression", systems.GetComponentInChildren<BusinessProgressionManager>()), ("interaction", interaction),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("listView", listView.gameObject), ("countText", count),
                ("scroll", scroll), ("cardPrefab", BuildCustomerCardPrefab()), ("emptyText", empty.gameObject), ("page", page),
                ("backButton", back), ("backLabel", back.GetComponentInChildren<TMP_Text>()));
            Wiring.SetList(ui, "tabs", tabs);
            page.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        private static RelationshipBarUI BuildRelationshipBar(string name, Transform parent, out RectTransform track)
        {
            RectTransform bar = ProgressBar(name, parent, out track);
            bar.GetComponent<Image>().color = Hex(0xF2919F);
            TMP_Text points = Label(name + "Points", track, "0/20", 30, Ink);
            Stretch(points.rectTransform, 14, 2, 14, 2);
            AutoSize(points, 18, 30);
            var ui = track.gameObject.AddComponent<RelationshipBarUI>();
            Wiring.Set(ui, ("bar", bar), ("pointsText", points));
            return ui;
        }

        private static CustomerCardUI BuildCustomerCardPrefab()
        {
            Image card = Panel("CustomerCard", null, Color.white);
            card.raycastTarget = true;
            card.rectTransform.sizeDelta = new Vector2(940, 214);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 214;
            element.preferredHeight = 214;
            var button = card.gameObject.AddComponent<Button>();
            AddButtonSound(button);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Image portrait = Picture("Portrait", card.transform, "Characters/customer_student");
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, new Vector2(0, 0.5f), new Vector2(108, 0), new Vector2(156, 190));

            TMP_Text Line(string name, float y, float width, float left, float font, Color color, TextAlignmentOptions alignment)
            {
                TMP_Text text = Label(name, card.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(left + width / 2, y), new Vector2(width, 54));
                text.alignment = alignment;
                AutoSize(text, 22, font);
                return text;
            }
            TMP_Text title = Line("CustomerCardName", -44, 400, 212, 42, Ink, TextAlignmentOptions.Left);
            TMP_Text level = Line("CustomerCardLevel", -44, 290, 620, 34, Orange, TextAlignmentOptions.Right);
            TMP_Text visits = Line("CustomerCardVisits", -100, 698, 212, 32, Ink, TextAlignmentOptions.Left);
            RelationshipBarUI bar = BuildRelationshipBar("CustomerCardBar", card.transform, out RectTransform track);
            Place(track, new Vector2(0, 1), new Vector2(561, -162), new Vector2(698, 48));

            var ui = card.gameObject.AddComponent<CustomerCardUI>();
            Wiring.Set(ui, ("button", button), ("portrait", portrait), ("nameText", title), ("levelText", level), ("visitsText", visits),
                ("relationship", bar));
            return SavePrefab(card.gameObject, "UI/CustomerCard").GetComponent<CustomerCardUI>();
        }

        private static CustomerPageUI BuildCustomerPage(Transform window)
        {
            RectTransform root = Rect("CustomerPage", window);
            Stretch(root);
            var top = new Vector2(0.5f, 1);

            TMP_Text Text(string name, Vector2 position, Vector2 size, float font, Color color, TextAlignmentOptions alignment, Transform parent = null)
            {
                TMP_Text text = Label(name, parent != null ? parent : root, "…", font, color);
                Place(text.rectTransform, top, position, size);
                text.alignment = alignment;
                AutoSize(text, 22, font);
                return text;
            }
            Image frame = Panel("PortraitFrame", root, Hex(0xFFE07A));
            Place(frame.rectTransform, top, new Vector2(-306, -206), new Vector2(288, 320));
            Image portrait = Picture("CustomerPagePortrait", frame.transform, "Characters/customer_student_happy");
            portrait.preserveAspect = true;
            Stretch(portrait.rectTransform, 12, 6, 12, 12);
            TMP_Text title = Text("CustomerPageName", new Vector2(150, -84), new Vector2(570, 76), 58, Red, TextAlignmentOptions.Left);
            TMP_Text character = Text("CustomerPageCharacter", new Vector2(150, -148), new Vector2(570, 48), 34, Orange, TextAlignmentOptions.Left);
            TMP_Text description = Text("CustomerPageDescription", new Vector2(150, -272), new Vector2(570, 176), 34, Ink, TextAlignmentOptions.TopLeft);

            Place(Picture("Heart", root, "UI/icon_heart").rectTransform, top, new Vector2(-416, -426), new Vector2(68, 68));
            TMP_Text level = Text("CustomerPageLevel", new Vector2(-200, -426), new Vector2(340, 60), 44, Ink, TextAlignmentOptions.Left);
            RelationshipBarUI bar = BuildRelationshipBar("CustomerPageBar", root, out RectTransform track);
            Place(track, top, new Vector2(222, -426), new Vector2(456, 54));
            TMP_Text next = Text("CustomerPageNext", new Vector2(0, -486), new Vector2(900, 48), 32, Green, TextAlignmentOptions.Left);

            Image stats = Panel("StatsCard", root, Color.white);
            Place(stats.rectTransform, top, new Vector2(0, -606), new Vector2(920, 168));
            TMP_Text left = Text("CustomerStats", new Vector2(-222, -84), new Vector2(420, 144), 34, Ink, TextAlignmentOptions.Left, stats.transform);
            TMP_Text right = Text("CustomerStats2", new Vector2(222, -84), new Vector2(420, 144), 34, Ink, TextAlignmentOptions.Left, stats.transform);

            Text("TasteCaption", new Vector2(0, -732), new Vector2(900, 54), 40, Green, TextAlignmentOptions.Center).text = "Sở thích";
            var tastes = new Object[4];
            for (int i = 0; i < tastes.Length; i++) tastes[i] = BuildTaste(root, i, new Vector2(0, -804 - i * 88));

            TMP_Text last = Text("CustomerLastVisit", new Vector2(0, -1146), new Vector2(900, 48), 32, Ink, TextAlignmentOptions.Center);
            Text("BenefitsCaption", new Vector2(0, -1214), new Vector2(900, 54), 40, Green, TextAlignmentOptions.Center).text = "Quyền lợi thân thiết";
            TMP_Text benefits = Text("CustomerBenefits", new Vector2(0, -1366), new Vector2(900, 232), 34, Ink, TextAlignmentOptions.TopLeft);

            var page = root.gameObject.AddComponent<CustomerPageUI>();
            Wiring.Set(page, ("portrait", portrait), ("nameText", title), ("characterText", character), ("descriptionText", description),
                ("levelText", level), ("relationship", bar), ("nextBenefitText", next), ("statsText", left), ("statsText2", right),
                ("lastVisitText", last), ("benefitsText", benefits));
            Wiring.SetList(page, "tastes", tastes);
            return page;
        }

        private static CustomerTasteUI BuildTaste(Transform parent, int index, Vector2 position)
        {
            Image row = Panel("CustomerTaste" + index, parent, Color.white);
            row.pixelsPerUnitMultiplier = 1.5f;
            Place(row.rectTransform, new Vector2(0.5f, 1), position, new Vector2(920, 80));
            Image icon = Picture("Icon", row.transform, "Ingredients/icon_pate");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(92, 66));
            TMP_Text text = Label("Label", row.transform, "???", 34, Ink);
            Stretch(text.rectTransform, 130, 8, 24, 8);
            text.alignment = TextAlignmentOptions.Left;
            AutoSize(text, 24, 34);
            var ui = row.gameObject.AddComponent<CustomerTasteUI>();
            Wiring.Set(ui, ("iconImage", icon), ("label", text));
            return ui;
        }
    }
}
