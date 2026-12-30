using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the full-screen windows of the business layer: story, shop, report and upgrades.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static readonly Color Scrim = new Color(0.12f, 0.05f, 0.02f, 0.7f);

        /// <summary>Full-screen window. The backdrop covers the notch area, the content stays in the safe area.</summary>
        private static RectTransform Screen(string name, RectTransform canvas, Color backdrop, out RectTransform content,
            out RectTransform host)
        {
            host = Rect(name, canvas);
            Stretch(host);
            var window = Rect("Window", host).gameObject.AddComponent<Image>();
            window.color = backdrop;
            Stretch(window.rectTransform);
            RectTransform safe = Rect("SafeArea", window.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            content = Rect("Content", safe);
            Stretch(content, 24, 20, 24, 20);
            return window.rectTransform;
        }

        private static IntroScreenUI BuildIntro(RectTransform canvas)
        {
            RectTransform window = Screen("Intro", canvas, Hex(0xFFD98F), out RectTransform content, out RectTransform host);

            RectTransform welcome = Rect("WelcomePage", content);
            Stretch(welcome);
            TMP_Text title = Label("Title", welcome, "BÁNH MÌ VIỆT NAM", 92, Red);
            Place(title.rectTransform, Middle, new Vector2(0, 700), new Vector2(980, 120));
            AutoSize(title, 60, 92);
            TMP_Text subtitle = Label("Subtitle", welcome, "Ông Chủ Ẩm Thực Đường Phố", 50, Ink);
            Place(subtitle.rectTransform, Middle, new Vector2(0, 610), new Vector2(980, 70));
            Image cart = Picture("Cart", welcome, "Environment/food_cart");
            Place(cart.rectTransform, Middle, new Vector2(0, 270), new Vector2(740, 578));
            Image card = Panel("StoryCard", welcome, Cream);
            Place(card.rectTransform, Middle, new Vector2(0, -210), new Vector2(940, 300));
            Outline(card.transform);
            TMP_Text story = Label("StoryText", card.transform, "Story", 42, Ink);
            Stretch(story.rectTransform, 44, 30, 44, 30);
            AutoSize(story, 30, 42);
            Button start = LabelledButton("StartButton", welcome, Green, "Bắt đầu kinh doanh", null);
            Place((RectTransform)start.transform, Middle, new Vector2(0, -480), new Vector2(700, 150));
            Button skip = LabelledButton("SkipTutorialButton", welcome, Orange, "Bỏ qua hướng dẫn", null);
            Place((RectTransform)skip.transform, Middle, new Vector2(0, -640), new Vector2(460, 110));

            RectTransform capital = Rect("CapitalPage", content);
            Stretch(capital);
            TMP_Text heading = Label("Heading", capital, "Vốn khởi nghiệp", 72, Ink);
            Place(heading.rectTransform, Middle, new Vector2(0, 560), new Vector2(980, 110));
            Image coin = Picture("Coin", capital, "UI/icon_coin");
            Place(coin.rectTransform, Middle, new Vector2(0, 300), new Vector2(330, 330));
            TMP_Text amount = Label("CapitalAmount", capital, "0đ", 130, Red);
            Place(amount.rectTransform, Middle, new Vector2(0, 30), new Vector2(980, 170));
            Image note = Panel("CapitalCard", capital, Cream);
            Place(note.rectTransform, Middle, new Vector2(0, -210), new Vector2(940, 260));
            Outline(note.transform);
            TMP_Text noteText = Label("CapitalText", note.transform, "Capital", 42, Ink);
            Stretch(noteText.rectTransform, 44, 30, 44, 30);
            AutoSize(noteText, 30, 42);
            Button take = LabelledButton("TakeMoneyButton", capital, Green, "Đi mua nguyên liệu", null);
            Place((RectTransform)take.transform, Middle, new Vector2(0, -480), new Vector2(700, 150));

            var intro = host.gameObject.AddComponent<IntroScreenUI>();
            Wiring.Set(intro, ("root", window.gameObject), ("welcomePage", welcome), ("cart", cart.rectTransform),
                ("welcomeText", story), ("startButton", start), ("skipButton", skip), ("capitalPage", capital),
                ("coin", coin.rectTransform), ("amountText", amount), ("capitalText", noteText), ("takeButton", take));
            window.gameObject.SetActive(false);
            return intro;
        }

        private static TutorialHighlightUI BuildHighlightOverlay(RectTransform canvas)
        {
            RectTransform host = Rect("TutorialHighlight", canvas);
            Stretch(host);
            RectTransform root = Rect("Overlay", host);
            Stretch(root);
            var blockers = new Object[4];
            for (int i = 0; i < blockers.Length; i++)
            {
                Image blocker = Solid("Blocker" + i, root, new Color(0.12f, 0.05f, 0.02f, 0.6f));
                blocker.raycastTarget = true;
                blockers[i] = blocker.rectTransform;
            }
            Image ring = Picture("Ring", root, "UI/highlight_ring");
            ring.type = Image.Type.Sliced;
            ring.fillCenter = false;
            ring.color = Hex(0xFFD23F);
            Image hand = Picture("Hand", root, "UI/hand_pointer");
            hand.rectTransform.sizeDelta = new Vector2(104, 121);

            var highlight = host.gameObject.AddComponent<TutorialHighlightUI>();
            Wiring.Set(highlight, ("root", root), ("ring", ring.rectTransform), ("hand", hand.rectTransform));
            Wiring.SetList(highlight, "blockers", blockers);
            root.gameObject.SetActive(false);
            return highlight;
        }

        private static DialogueUI BuildDialogue(RectTransform canvas, CookingInteractionManager interaction)
        {
            RectTransform host = Rect("Dialogue", canvas);
            Stretch(host);
            var tap = Rect("TapArea", host).gameObject.AddComponent<Image>();
            tap.color = new Color(0.12f, 0.05f, 0.02f, 0.35f);
            Stretch(tap.rectTransform);
            var button = tap.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            RectTransform safe = Rect("SafeArea", tap.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            RectTransform box = Rect("Box", safe);
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1, 0);
            box.pivot = new Vector2(0.5f, 0);
            box.offsetMin = new Vector2(24, 40);
            box.offsetMax = new Vector2(-24, 400);

            Image portrait = Picture("Portrait", box, "Characters/customer_auntie");
            Place(portrait.rectTransform, new Vector2(0, 1), new Vector2(176, 90), new Vector2(330, 400));
            Image panel = Panel("Panel", box, Cream);
            Stretch(panel.rectTransform, 0, 0, 0, 80);
            Outline(panel.transform);
            Image plate = Panel("NamePlate", box, Orange);
            Place(plate.rectTransform, new Vector2(0, 1), new Vector2(190, -80), new Vector2(300, 68));
            TMP_Text speaker = Label("Speaker", plate.transform, "Name", 40, Color.white);
            Stretch(speaker.rectTransform, 16, 4, 16, 4);
            AutoSize(speaker, 26, 40);
            TMP_Text line = Label("Line", panel.transform, "Line", 44, Ink);
            Stretch(line.rectTransform, 48, 58, 48, 48);
            line.alignment = TextAlignmentOptions.TopLeft;
            AutoSize(line, 32, 44);
            TMP_Text prompt = Label("Prompt", panel.transform, "Chạm để tiếp tục", 28, Orange);
            Place(prompt.rectTransform, new Vector2(1, 0), new Vector2(-150, 34), new Vector2(260, 40));

            var dialogue = host.gameObject.AddComponent<DialogueUI>();
            Wiring.Set(dialogue, ("interaction", interaction), ("root", tap.gameObject), ("box", box), ("tapArea", button),
                ("portrait", portrait), ("nameText", speaker), ("lineText", line));
            tap.gameObject.SetActive(false);
            return dialogue;
        }

        /// <summary>Later windows are drawn above earlier ones: shop, questions, story.</summary>
        private static void BuildBusinessWindows(RectTransform canvas, RectTransform topBar, GameObject systems,
            Workspace workspace, Button settingsButton, Button shopButton, PrototypeDataBuilder.PrototypeData data)
        {
            var game = systems.GetComponentInChildren<GameManager>();
            var money = systems.GetComponentInChildren<MoneyManager>();
            var inventory = systems.GetComponentInChildren<InventoryManager>();
            var shop = systems.GetComponentInChildren<IngredientShopManager>();

            var progression = systems.GetComponentInChildren<BusinessProgressionManager>();
            var accounts = systems.GetComponentInChildren<DailyReportManager>();

            BuildQualityResult(canvas, game, systems.GetComponentInChildren<CookingManager>(), workspace, data);
            BuildLowStockBadge(shopButton, inventory, shop);
            ConfirmDialogUI confirm = BuildConfirmDialog(canvas, workspace.Interaction);
            UpgradeScreenUI upgrades = BuildUpgrades(canvas, systems, workspace.Interaction, confirm);
            IngredientShopUI shopUI = BuildShop(canvas, shopButton, game, shop, money, inventory, workspace.Interaction, confirm,
                upgrades, progression, data.Catalog);
            BuildDailyReport(canvas, game, accounts, money, inventory, shop, upgrades);
            BuildRecipeBook(canvas, systems, workspace.Interaction, data);
            BuildMissions(canvas, systems, workspace.Interaction);
            BuildCustomerBook(canvas, systems, workspace.Interaction);
            BuildReputationLevelUp(canvas, game, systems, workspace.Interaction);
            BuildRecipeUnlocked(canvas, game, systems, workspace.Interaction);
            BuildEvents(canvas, systems, game, workspace.Interaction);
            upgrades.transform.SetAsLastSibling();
            BuildSettings(canvas, settingsButton, game, workspace.Interaction, confirm);
            confirm.transform.SetAsLastSibling();

            BuildNotices(canvas, systems);

            IntroScreenUI intro = BuildIntro(canvas);
            TutorialHighlightUI highlight = BuildHighlightOverlay(canvas);
            DialogueUI dialogue = BuildDialogue(canvas, workspace.Interaction);
            var bankruptcy = AddSystem<BankruptcyManager>(systems);
            Wiring.Set(bankruptcy, ("game", game), ("shop", shop), ("accounts", accounts),
                ("settings", data.Business), ("story", data.Story), ("dialogue", dialogue), ("confirm", confirm));
            RectTransform Named(string name) => canvas.GetComponentsInChildren<RectTransform>(true).First(item => item.name == name);
            var targets = AddSystem<TutorialTargets>(systems);
            Wiring.Set(targets, ("catalog", data.Catalog), ("ingredients", canvas.GetComponentInChildren<IngredientPanelUI>()),
                ("knife", workspace.KnifeRest.GetComponent<KnifeTool>()), ("wholeBread", Named("BreadWhole")),
                ("oven", Named("Oven")), ("sliceBowl", Named("SliceBowl")), ("completeButton", Named("CompleteOrderButton")),
                ("money", (RectTransform)topBar.Find("Money")), ("shop", (RectTransform)shopButton.transform));
            var tutorial = AddSystem<TutorialManager>(systems);
            Wiring.Set(tutorial, ("game", game), ("money", money), ("shop", shop), ("catalog", data.Catalog),
                ("story", data.Story), ("intro", intro), ("dialogue", dialogue), ("highlight", highlight),
                ("shopUI", shopUI), ("confirm", confirm), ("drags", workspace.Drags), ("targets", targets),
                ("orders", systems.GetComponentInChildren<OrderManager>()),
                ("evaluator", systems.GetComponentInChildren<CookingProgressEvaluator>()));

            Wiring.Set(canvas.GetComponentInChildren<EventAnnouncementUI>(true), "tutorial", tutorial);

            var save = AddSystem<SaveManager>(systems);
            Wiring.Set(save, ("catalog", data.Catalog), ("game", game), ("money", money), ("inventory", inventory),
                ("progress", systems.GetComponentInChildren<GameProgress>()), ("accounts", accounts),
                ("orders", systems.GetComponentInChildren<OrderManager>()),
                ("cooking", systems.GetComponentInChildren<CookingManager>()),
                ("cutting", Object.FindFirstObjectByType<CucumberCuttingController>(FindObjectsInactive.Include)),
                ("shop", shop), ("progression", progression), ("bankruptcy", bankruptcy), ("tutorial", tutorial),
                ("evaluator", systems.GetComponentInChildren<OrderEvaluator>()),
                ("upgrades", systems.GetComponentInChildren<ShopUpgradeManager>()),
                ("missions", systems.GetComponentInChildren<DailyMissionManager>()),
                ("regulars", systems.GetComponentInChildren<RegularCustomerManager>()),
                ("visits", systems.GetComponentInChildren<CustomerVisitPlanner>()),
                ("events", systems.GetComponentInChildren<DailyEventManager>()),
                ("reputation", systems.GetComponentInChildren<ReputationManager>()),
                ("reputationEffects", systems.GetComponentInChildren<ReputationEffects>()),
                ("recipes", systems.GetComponentInChildren<RecipeUnlockManager>()));
        }

        private static void BuildLowStockBadge(Button shopButton, InventoryManager inventory, IngredientShopManager shop)
        {
            Image badge = Picture("LowStockBadge", shopButton.transform, "UI/circle");
            badge.color = Red;
            Place(badge.rectTransform, Vector2.one, new Vector2(-16, -14), new Vector2(50, 50));
            TMP_Text count = Label("Count", badge.transform, "0", 30, Color.white);
            Stretch(count.rectTransform);
            var ui = shopButton.gameObject.AddComponent<LowStockBadgeUI>();
            Wiring.Set(ui, ("shop", shop), ("inventory", inventory), ("badge", badge.gameObject), ("countText", count));
        }

        private static ConfirmDialogUI BuildConfirmDialog(RectTransform canvas, CookingInteractionManager interaction)
        {
            RectTransform host = Rect("ConfirmDialog", canvas);
            Stretch(host);
            Image scrim = Solid("Question", host, Scrim);
            scrim.raycastTarget = true;
            Stretch(scrim.rectTransform);
            Image window = Panel("Window", scrim.transform, Cream);
            window.raycastTarget = true;
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(920, 860));
            Outline(window.transform);
            TMP_Text title = Label("QuestionTitle", window.transform, "Title", 58, Ink);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -85), new Vector2(820, 90));
            TMP_Text message = Label("QuestionText", window.transform, "Message", 42, Ink);
            Stretch(message.rectTransform, 56, 210, 56, 150);
            AutoSize(message, 28, 42);

            var buttons = Rect("Buttons", window.transform).gameObject.AddComponent<HorizontalLayoutGroup>();
            var row = (RectTransform)buttons.transform;
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1, 0);
            row.offsetMin = new Vector2(46, 44);
            row.offsetMax = new Vector2(-46, 184);
            Configure(buttons, 24, new RectOffset());
            Button cancel = LabelledButton("CancelButton", row, Orange, "Hủy", null);
            Element(cancel, 300, 0).flexibleWidth = 1;
            Button yes = LabelledButton("ConfirmButton", row, Green, "OK", null);
            Element(yes, 300, 0).flexibleWidth = 1;

            var dialog = host.gameObject.AddComponent<ConfirmDialogUI>();
            Wiring.Set(dialog, ("interaction", interaction), ("root", scrim.gameObject), ("window", window.rectTransform),
                ("titleText", title), ("messageText", message), ("confirmButton", yes),
                ("confirmLabel", yes.GetComponentInChildren<TMP_Text>()), ("cancelButton", cancel));
            scrim.gameObject.SetActive(false);
            return dialog;
        }

        private static ShopItemUI BuildShopItemPrefab()
        {
            Image card = Panel("ShopItem", null, Cream);
            card.rectTransform.sizeDelta = new Vector2(508, 226);
            // Drags that start between the buttons scroll the list.
            card.raycastTarget = true;
            Outline(card.transform);
            Image icon = Picture("Icon", card.transform, "Ingredients/icon_pate");
            Place(icon.rectTransform, new Vector2(0, 1), new Vector2(76, -74), new Vector2(112, 112));

            TMP_Text Line(string name, string text, float top, float size, Color color)
            {
                TMP_Text label = Label(name, card.transform, text, size, color);
                label.rectTransform.anchorMin = new Vector2(0, 1);
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(144, -top - 40);
                label.rectTransform.offsetMax = new Vector2(-20, -top);
                label.alignment = TextAlignmentOptions.Left;
                AutoSize(label, 20, size);
                return label;
            }
            TMP_Text title = Line("ItemName", "Ingredient", 16, 34, Ink);
            TMP_Text price = Line("Price", "0đ/phần", 56, 30, Orange);
            TMP_Text owned = Line("Owned", "Đang có: 0", 94, 30, Green);

            Button minus = MakeButton("MinusButton", card.transform, Orange);
            Place((RectTransform)minus.transform, Vector2.zero, new Vector2(66, 50), new Vector2(92, 84));
            Stretch(Picture("Icon", minus.transform, "UI/icon_minus").rectTransform, 20, 20, 20, 12);
            TMP_Text quantity = Label("Quantity", card.transform, "0", 42, Ink);
            Place(quantity.rectTransform, Vector2.zero, new Vector2(156, 54), new Vector2(84, 60));
            Button plus = MakeButton("PlusButton", card.transform, Green);
            Place((RectTransform)plus.transform, Vector2.zero, new Vector2(246, 50), new Vector2(92, 84));
            Stretch(Picture("Icon", plus.transform, "UI/icon_plus").rectTransform, 20, 20, 20, 12);
            TMP_Text cost = Label("Cost", card.transform, "0đ", 38, Ink);
            Place(cost.rectTransform, new Vector2(1, 0), new Vector2(-112, 54), new Vector2(190, 60));
            cost.alignment = TextAlignmentOptions.Right;
            AutoSize(cost, 24, 38);

            var item = card.gameObject.AddComponent<ShopItemUI>();
            Wiring.Set(item, ("iconImage", icon), ("nameText", title), ("priceText", price), ("ownedText", owned),
                ("quantityText", quantity), ("costText", cost), ("minusButton", minus),
                ("minus", minus.gameObject.AddComponent<HoldRepeatButton>()),
                ("plus", plus.gameObject.AddComponent<HoldRepeatButton>()));
            return SavePrefab(card.gameObject, "UI/ShopItem").GetComponent<ShopItemUI>();
        }

        private static IngredientShopUI BuildShop(RectTransform canvas, Button openButton, GameManager game,
            IngredientShopManager shop, MoneyManager money, InventoryManager inventory,
            CookingInteractionManager interaction, ConfirmDialogUI confirm, UpgradeScreenUI upgrades,
            BusinessProgressionManager progression, IngredientCatalog catalog)
        {
            RectTransform window = Screen("Shop", canvas, Hex(0xFFD98F), out RectTransform content, out RectTransform host);
            // Block the kitchen behind the window.
            window.GetComponent<Image>().raycastTarget = true;
            Configure(content.gameObject.AddComponent<VerticalLayoutGroup>(), 16, new RectOffset());

            RectTransform header = Row("Header", content, 120);
            TMP_Text title = Label("ShopTitle", header, "Cửa Hàng", 60, Ink);
            Stretch(title.rectTransform, 8, 0, 420, 0);
            title.alignment = TextAlignmentOptions.Left;
            AutoSize(title, 40, 60);
            Image purse = Panel("Balance", header, Cream);
            purse.rectTransform.anchorMin = new Vector2(1, 0);
            purse.rectTransform.anchorMax = Vector2.one;
            purse.rectTransform.offsetMin = new Vector2(-400, 4);
            purse.rectTransform.offsetMax = new Vector2(0, -4);
            Outline(purse.transform);
            Place(Picture("Icon", purse.transform, "UI/icon_coin").rectTransform, new Vector2(0, 0.5f), new Vector2(60, 0),
                new Vector2(76, 76));
            TMP_Text balance = Label("ShopBalance", purse.transform, "0đ", 48, Ink);
            Stretch(balance.rectTransform, 108, 8, 20, 8);
            AutoSize(balance, 28, 48);

            RectTransform listArea = Row("Items", content, 600, 1);
            Image listBack = Solid("Viewport", listArea, new Color(1, 1, 1, 0));
            listBack.raycastTarget = true;
            Stretch(listBack.rectTransform);
            listBack.gameObject.AddComponent<RectMask2D>();
            RectTransform grid = Rect("Grid", listBack.transform);
            grid.anchorMin = new Vector2(0, 1);
            grid.anchorMax = Vector2.one;
            grid.pivot = new Vector2(0.5f, 1);
            grid.sizeDelta = Vector2.zero;
            var cells = grid.gameObject.AddComponent<GridLayoutGroup>();
            cells.cellSize = new Vector2(508, 226);
            cells.spacing = new Vector2(16, 14);
            cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            cells.constraintCount = 2;
            cells.childAlignment = TextAnchor.UpperCenter;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = listArea.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = listBack.rectTransform;
            scroll.content = grid;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform cartRow = Row("Cart", content, 170);
            Image cart = Panel("Panel", cartRow, Cream);
            Stretch(cart.rectTransform);
            Outline(cart.transform);
            TMP_Text count = Label("CartCount", cart.transform, "Giỏ hàng: 0 món", 40, Orange);
            count.alignment = TextAlignmentOptions.Left;
            Place(count.rectTransform, new Vector2(0, 0.5f), new Vector2(250, 34), new Vector2(420, 56));
            TMP_Text left = Label("MoneyLeft", cart.transform, "Còn lại", 36, Ink);
            left.alignment = TextAlignmentOptions.Left;
            Place(left.rectTransform, new Vector2(0, 0.5f), new Vector2(270, -34), new Vector2(460, 56));
            AutoSize(left, 26, 36);
            TMP_Text total = Label("CartTotal", cart.transform, "Tổng: 0đ", 54, Ink);
            total.alignment = TextAlignmentOptions.Right;
            Place(total.rectTransform, new Vector2(1, 0.5f), new Vector2(-270, 0), new Vector2(480, 90));
            AutoSize(total, 34, 54);

            Button ButtonIn(RectTransform row, string name, Color color, string label, string icon, float width)
            {
                Button button = LabelledButton(name, row, color, label, icon);
                Element(button, width, 0).flexibleWidth = 1;
                return button;
            }
            RectTransform first = Row("CartButtons", content, 122);
            Configure(first.gameObject.AddComponent<HorizontalLayoutGroup>(), 20, new RectOffset());
            Button list = ButtonIn(first, "ShoppingListButton", Orange, "Mua đủ hôm nay", null, 330);
            Button better = ButtonIn(first, "UpgradesButton", Green, "Nâng cấp", null, 330);
            Button clear = ButtonIn(first, "ClearCartButton", Red, "Xóa giỏ", null, 330);
            RectTransform second = Row("ShopButtons", content, 140);
            Configure(second.gameObject.AddComponent<HorizontalLayoutGroup>(), 20, new RectOffset());
            Button buy = ButtonIn(second, "BuyButton", Green, "Mua", "UI/icon_shop", 440);
            Button leave = ButtonIn(second, "LeaveShopButton", Orange, "Mở quầy", null, 440);

            // Over the title, so messages never cover the quantity buttons or the balance.
            ToastUI toast = BuildToast(header);
            toast.name = "ShopToast";
            Place((RectTransform)toast.transform, new Vector2(0, 0.5f), new Vector2(302, 0), new Vector2(604, 104));

            var ui = host.gameObject.AddComponent<IngredientShopUI>();
            Wiring.Set(ui, ("game", game), ("shop", shop), ("money", money), ("inventory", inventory),
                ("interaction", interaction), ("root", window.gameObject), ("shopButton", openButton),
                ("balanceText", balance), ("itemContainer", grid), ("itemPrefab", BuildShopItemPrefab()), ("toast", toast),
                ("confirm", confirm), ("cartCountText", count), ("totalText", total), ("remainingText", left),
                ("listButton", list), ("clearButton", clear), ("upgradesButton", better), ("upgrades", upgrades), ("progression", progression),
                ("shopUpgrades", progression.transform.parent.GetComponentInChildren<ShopUpgradeManager>()),
                ("catalog", catalog), ("buyButton", buy), ("leaveButton", leave),
                ("leaveLabel", leave.GetComponentInChildren<TMP_Text>()));
            window.gameObject.SetActive(false);
            return ui;
        }

        private static DailyReportUI BuildDailyReport(RectTransform canvas, GameManager game, DailyReportManager accounts,
            MoneyManager money, InventoryManager inventory, IngredientShopManager shop, UpgradeScreenUI upgrades)
        {
            RectTransform backdrop = Screen("DailyReport", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("Report", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(980, 1600));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text title = Label("ReportTitle", window.transform, "Kết quả ngày 1", 72, Red);
            Place(title.rectTransform, top, new Vector2(0, -90), new Vector2(860, 100));
            TMP_Text labels = Label("ReportLabels", window.transform, "Khách đã phục vụ", 38, Ink);
            Place(labels.rectTransform, top, new Vector2(-150, -385), new Vector2(560, 450));
            labels.alignment = TextAlignmentOptions.TopLeft;
            labels.lineSpacing = 14;
            TMP_Text values = Label("ReportValues", window.transform, "0", 38, Ink);
            Place(values.rectTransform, top, new Vector2(250, -385), new Vector2(360, 450));
            values.alignment = TextAlignmentOptions.TopRight;
            values.lineSpacing = 14;

            TMP_Text Total(string name, string caption, float y, Color color)
            {
                Image bar = Panel(name + "Bar", window.transform, new Color(0.91f, 0.46f, 0.16f, 0.18f));
                Place(bar.rectTransform, top, new Vector2(0, y), new Vector2(880, 104));
                TMP_Text label = Label("Caption", bar.transform, caption, 46, Ink);
                Stretch(label.rectTransform, 30, 4, 420, 4);
                label.alignment = TextAlignmentOptions.Left;
                TMP_Text value = Label(name, bar.transform, "0đ", 56, color);
                Stretch(value.rectTransform, 400, 4, 30, 4);
                value.alignment = TextAlignmentOptions.Right;
                AutoSize(value, 34, 56);
                return value;
            }
            TMP_Text profit = Total("NetProfit", "Lãi ròng", -690, Green);
            TMP_Text balance = Total("RemainingMoney", "Tiền hiện có", -808, Ink);

            TMP_Text stockTitle = Label("StockTitle", window.transform, "Nguyên liệu còn lại", 44, Orange);
            Place(stockTitle.rectTransform, top, new Vector2(0, -915), new Vector2(860, 60));
            TMP_Text stock = Label("StockList", window.transform, "Không còn gì", 38, Ink);
            Place(stock.rectTransform, top, new Vector2(0, -1065), new Vector2(860, 220));
            stock.alignment = TextAlignmentOptions.Top;
            AutoSize(stock, 26, 38);
            TMP_Text low = Label("LowStock", window.transform, "Sắp hết", 36, Red);
            Place(low.rectTransform, top, new Vector2(0, -1255), new Vector2(860, 140));
            AutoSize(low, 24, 36);

            var row = Rect("ReportButtons", window.transform).gameObject.AddComponent<HorizontalLayoutGroup>();
            Place((RectTransform)row.transform, new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(880, 150));
            Configure(row, 24, new RectOffset());
            Button better = LabelledButton("ReportUpgradesButton", row.transform, Orange, "Nâng cấp", "UI/icon_upgrade");
            Element(better, 360, 0).flexibleWidth = 1;
            Button next = LabelledButton("NextDayButton", row.transform, Green, "Ngày tiếp theo", null);
            Element(next, 360, 0).flexibleWidth = 1;

            var ui = host.gameObject.AddComponent<DailyReportUI>();
            Wiring.Set(ui, ("game", game), ("accounts", accounts), ("money", money), ("inventory", inventory),
                ("shop", shop), ("upgrades", upgrades), ("upgradesButton", better), ("root", backdrop.gameObject), ("window", window.rectTransform), ("titleText", title),
                ("labelsText", labels), ("valuesText", values), ("profitText", profit), ("balanceText", balance),
                ("inventoryText", stock), ("lowStockText", low), ("nextDayButton", next));
            backdrop.gameObject.SetActive(false);
            return ui;
        }
    }
}
