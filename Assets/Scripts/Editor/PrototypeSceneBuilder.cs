using System.Linq;
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>
    /// Generates the prototype prefabs and Gameplay scene. Rebuilding replaces them, so once the
    /// scene is being edited by hand this menu item should no longer be used.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Gameplay.unity";
        private const string PrefabRoot = "Assets/Prefabs/";

        private static readonly Color Ink = Hex(0x5B2D18);
        private static readonly Color Cream = Hex(0xFFF6E2);
        private static readonly Color Orange = Hex(0xE8752A);
        private static readonly Color Green = Hex(0x3E8E41);
        private static readonly Color Red = Hex(0xD6453D);

        private static TMP_FontAsset font;

        [MenuItem("Banh Mi/Rebuild Prototype Scene and Data")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild prototype?",
                "This overwrites Gameplay.unity, the Banh Mi prefabs and the starter ScriptableObjects. " +
                "Manual changes to them will be lost.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Build();
        }

        public static void Build()
        {
            // Open the new scene first: switching scenes unloads assets that nothing references yet.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            font = PrototypeDataBuilder.LoadOrCreateFont();
            PrototypeDataBuilder.PrototypeData data = PrototypeDataBuilder.Build();

            SandwichPiece piecePrefab = BuildPiecePrefab();
            CucumberSlice slicePrefab = BuildSlicePrefab();
            IngredientButtonUI buttonPrefab = BuildIngredientButtonPrefab();
            SandwichItemUI itemPrefab = BuildSandwichItemPrefab();
            GameObject customerPrefab = BuildCustomerPrefab();
            GameObject sandwichPrefab = BuildSandwichPrefab();

            BuildCamera();
            BuildEventSystem();

            // ---- Systems
            var systems = new GameObject("Systems");
            var inventory = AddSystem<InventoryManager>(systems);
            var money = AddSystem<MoneyManager>(systems);
            var accounts = AddSystem<DailyReportManager>(systems);
            var progress = AddSystem<GameProgress>(systems);
            var progression = AddSystem<BusinessProgressionManager>(systems);
            var orders = AddSystem<OrderManager>(systems);
            var cooking = AddSystem<CookingManager>(systems);
            var customers = AddSystem<CustomerManager>(systems);
            var game = AddSystem<GameManager>(systems);
            var shop = AddSystem<IngredientShopManager>(systems);

            Wiring.Set(progression, ("catalog", data.Catalog), ("data", data.Progression));
            Wiring.Set(cooking, ("catalog", data.Catalog), ("inventory", inventory));
            Wiring.Set(accounts, "money", money);
            Wiring.Set(shop, ("catalog", data.Catalog), ("accounts", accounts), ("money", money), ("inventory", inventory), ("orders", orders),
                ("cooking", cooking), ("progression", progression));

            AddReputationSystems(systems, orders, game, accounts, data);
            AddRecipeSystem(systems, progression, orders, game, progress, money);
            ShopUpgradeManager upgrades = AddUpgradeSystem(systems, game, data);
            AddMissionSystems(systems, game, data);
            AddCustomerSystems(systems, orders, game, data);
            AddEventSystems(systems, orders, game, data);

            GameSoundPlayer sounds = AddSoundSystems(systems);

            // ---- Canvas
            RectTransform canvas = BuildCanvas();
            BuildBackground(canvas);

            RectTransform safeArea = Rect("SafeArea", canvas);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform layout = Rect("Layout", safeArea);
            Stretch(layout);
            var column = layout.gameObject.AddComponent<VerticalLayoutGroup>();
            // Tight, so that the line about events still fits on a 1080x1920 screen.
            Configure(column, 6, new RectOffset(24, 24, 10, 8));

            // Fixed-height rows; the customer and cooking areas absorb extra height on tall phones.
            RectTransform topBar = Row("TopBar", layout, 116);
            RectTransform eventRow = Row("EventRow", layout, 56);
            RectTransform reputationRow = Row("ReputationBar", layout, 64);
            RectTransform customerArea = Row("CustomerArea", layout, 376, 1);
            RectTransform cookingArea = Row("CookingArea", layout, 530, 1);
            RectTransform contents = Row("SandwichContents", layout, 132);
            RectTransform ingredientArea = Row("IngredientPanel", layout, 440);
            RectTransform actionBar = Row("ActionBar", layout, 138);

            Button settingsButton = BuildTopBar(topBar, money, progress, game, out Button shopButton);
            CustomerController customer = BuildCustomerArea(customerArea, customerPrefab, orders, game);
            Workspace workspace = BuildCookingArea(cookingArea, canvas, sandwichPrefab, piecePrefab, cooking, sounds, data);
            SandwichView sandwichView = workspace.SandwichView;
            BuildContents(contents, cooking, itemPrefab);
            IngredientPanelUI panel = BuildIngredientPanel(ingredientArea, data.Catalog, cooking, inventory, buttonPrefab, workspace);
            SpreadingController spreading = BuildSpreading(cookingArea, workspace, cooking, panel, data.Catalog);
            IngredientData cucumber = data.Catalog.Ingredients.First(item => item.PreparedForm != null);
            CucumberCuttingController cutting = BuildCutting(cookingArea, workspace, cooking, inventory, game, data.Cutting,
                cucumber.PreparedForm, slicePrefab);
            Wiring.SetList(workspace.Interaction, "receivers",
                new Object[] { workspace.Toasting, workspace.Placement, spreading, cutting });
            BuildQuality(cookingArea, workspace, cooking, orders, game, spreading, cutting, data);
            ConnectUpgradesToCooking(upgrades, workspace, spreading, cutting);
            BuildShopVisuals(upgrades, canvas, cookingArea, data);
            BuildActionBar(actionBar, cooking);

            ToastUI toast = BuildToast(cookingArea);
            BuildBusinessWindows(canvas, topBar, systems, workspace, settingsButton, shopButton, data);
            ReputationDetailsUI details = BuildReputationDetails(canvas, systems, workspace.Interaction, data);
            details.transform.SetSiblingIndex(canvas.Find("QualityResult").GetSiblingIndex());
            BuildReputationBar(reputationRow, customerArea, systems, details, data);
            BuildBookButtons(reputationRow, canvas, systems, canvas.GetComponentInChildren<RecipeBookUI>(true));
            BuildMissionButtons(reputationRow, canvas, systems.GetComponentInChildren<DailyMissionManager>(),
                canvas.GetComponentInChildren<DailyMissionsUI>(true));
            BuildCustomerBookButtons(reputationRow, canvas, canvas.GetComponentInChildren<CustomerBookUI>(true));
            BuildEventIndicator(layout, eventRow, systems, canvas.GetComponentInChildren<DailyEventsUI>(true));

            var ui = canvas.gameObject.AddComponent<UIManager>();
            Wiring.Set(ui, ("orders", orders), ("cooking", cooking), ("interaction", workspace.Interaction),
                ("toast", toast));
            Wiring.Set(customers, ("orders", orders), ("customer", customer));
            Wiring.Set(game, ("catalog", data.Catalog), ("settings", data.Business), ("inventory", inventory), ("money", money),
                ("progress", progress), ("orders", orders), ("cooking", cooking), ("shop", shop), ("accounts", accounts),
                ("progression", progression),
                ("evaluator", systems.GetComponentInChildren<OrderEvaluator>()), ("customers", customers), ("sandwichView", sandwichView));

            ConnectSounds(canvas, systems, sounds);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Banh Mi: prototype scene built at " + ScenePath);
        }

        // ------------------------------------------------------------------ scene basics

        private static T AddSystem<T>(GameObject parent) where T : Component
        {
            var child = new GameObject(typeof(T).Name);
            child.transform.SetParent(parent.transform, false);
            return child.AddComponent<T>();
        }

        private static void BuildCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex(0x7FD0F2);
            // Everything is drawn by the overlay canvas, so the camera only clears the screen.
            camera.cullingMask = 0;
            cameraObject.AddComponent<AudioListener>();
        }

        private static void BuildEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static RectTransform BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            // Expand never makes the canvas smaller than 1080x1920, so nothing is cut off on tablets.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)canvasObject.transform;
        }

        private static void BuildBackground(RectTransform canvas)
        {
            Image street = Picture("StreetBackground", canvas, "Environment/street_background");
            RectTransform rect = street.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = Vector2.zero;
            var fitter = street.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = 1440f / 1400f;
        }

        // ------------------------------------------------------------------ top bar

        private static Button BuildTopBar(RectTransform root, MoneyManager money, GameProgress progress,
            GameManager game, out Button shop)
        {
            var row = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(row, 14, new RectOffset());

            TMP_Text moneyText = BuildStat(root, "Money", "UI/icon_coin", 316, 1.4f);
            TMP_Text dayText = BuildStat(root, "Day", "UI/icon_day", 240, 1);
            TMP_Text servedText = BuildStat(root, "CustomersServed", "UI/icon_customer", 194, 0.8f);

            shop = MakeButton("ShopButton", root, Green);
            Element(shop, 116, 0);
            Image bag = Picture("Icon", shop.transform, "UI/icon_shop");
            Place(bag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(76, 76));

            Button settings = MakeButton("SettingsButton", root, Orange);
            Element(settings, 116, 0);
            Image gear = Picture("Icon", settings.transform, "UI/icon_gear");
            Place(gear.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(66, 66));

            var topBar = root.gameObject.AddComponent<TopBarUI>();
            Wiring.Set(topBar, ("money", money), ("progress", progress), ("game", game),
                ("upgrades", game.transform.root.GetComponentInChildren<ShopUpgradeManager>()), ("moneyText", moneyText),
                ("dayText", dayText), ("servedText", servedText));
            return settings;
        }

        private static TMP_Text BuildStat(RectTransform parent, string name, string icon, float width, float flexible)
        {
            Image panel = Panel(name, parent, Cream);
            Outline(panel.transform);
            LayoutElement element = Element(panel, width, 0);
            element.flexibleWidth = flexible;

            Image image = Picture("Icon", panel.transform, icon);
            Place(image.rectTransform, new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(72, 72));

            TMP_Text text = Label("Value", panel.transform, "0", 42, Ink);
            Stretch(text.rectTransform, 96, 8, 16, 8);
            text.alignment = TextAlignmentOptions.Midline;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(text, 24, 42);
            return text;
        }

        // ------------------------------------------------------------------ customer

        private static GameObject BuildCustomerPrefab()
        {
            RectTransform root = Rect("Customer", null);
            root.sizeDelta = new Vector2(330, 400);
            Image image = Picture("Character", root, "Characters/customer_student");
            Stretch(image.rectTransform);
            var controller = root.gameObject.AddComponent<CustomerController>();
            Wiring.Set(controller, "characterImage", image);
            return SavePrefab(root.gameObject, "Customers/Customer");
        }

        private static CustomerController BuildCustomerArea(RectTransform root, GameObject prefab,
            OrderManager orders, GameManager game)
        {
            GameObject customer = Spawn(prefab, root);
            // Slightly below the row, so the counter overlaps the customer.
            Place((RectTransform)customer.transform, Vector2.zero, new Vector2(170, 176), new Vector2(330, 400));

            RectTransform bubble = Rect("SpeechBubble", root);
            bubble.anchorMin = Vector2.zero;
            bubble.anchorMax = new Vector2(1, 0);
            bubble.pivot = new Vector2(0, 0.35f);
            bubble.offsetMin = new Vector2(372, 48);
            bubble.offsetMax = new Vector2(0, 368);

            Image panel = Panel("Panel", bubble, Color.white);
            Stretch(panel.rectTransform);
            Outline(panel.transform);
            Image tail = Picture("Tail", bubble, "UI/bubble_tail");
            Place(tail.rectTransform, new Vector2(0, 0.35f), new Vector2(-26, 0), new Vector2(70, 60));

            TMP_Text nameText = Label("CustomerName", bubble, "Customer", 34, Orange);
            nameText.alignment = TextAlignmentOptions.TopLeft;
            TopStrip(nameText.rectTransform, 22, 46);

            TMP_Text line = Label("OrderLine", bubble, "Order", 40, Ink);
            line.alignment = TextAlignmentOptions.Left;
            TopStrip(line.rectTransform, 70, 110);
            AutoSize(line, 28, 40);

            TMP_Text list = Label("OrderIngredients", bubble, "Ingredients", 32, Green);
            list.alignment = TextAlignmentOptions.TopLeft;
            TopStrip(list.rectTransform, 188, 116);
            AutoSize(list, 24, 32);

            var bubbleUI = root.gameObject.AddComponent<OrderBubbleUI>();
            Wiring.Set(bubbleUI, ("orders", orders), ("reputation", orders.transform.root.GetComponentInChildren<ReputationEffects>()),
                ("regulars", orders.transform.root.GetComponentInChildren<RegularCustomerManager>()), ("bubble", bubble),
                ("customerNameText", nameText), ("orderLineText", line), ("ingredientsText", list));
            return customer.GetComponent<CustomerController>();
        }

        // ------------------------------------------------------------------ cooking

        private static SandwichItemUI BuildSandwichItemPrefab()
        {
            Button button = MakeButton("SandwichItem", null, Color.white);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(150, 112);
            Element(button, 150, 112);

            Image icon = Picture("Icon", rect, "Ingredients/icon_pate");
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(48, 5), new Vector2(76, 76));
            TMP_Text count = Label("Count", rect, "x1", 36, Ink);
            Place(count.rectTransform, new Vector2(1, 0), new Vector2(-34, 38), new Vector2(66, 44));

            Image minus = Picture("RemoveBadge", rect, "UI/circle");
            minus.color = Red;
            Place(minus.rectTransform, Vector2.one, new Vector2(-28, -28), new Vector2(42, 42));
            Image minusIcon = Picture("Icon", minus.transform, "UI/icon_minus");
            Stretch(minusIcon.rectTransform, 5, 5, 5, 5);

            var item = button.gameObject.AddComponent<SandwichItemUI>();
            Wiring.Set(item, ("button", button), ("iconImage", icon), ("countText", count));
            return SavePrefab(button.gameObject, "UI/SandwichItem").GetComponent<SandwichItemUI>();
        }

        private static void BuildContents(RectTransform root, CookingManager cooking, SandwichItemUI itemPrefab)
        {
            Image panel = Panel("Panel", root, new Color(0.24f, 0.11f, 0.05f, 0.55f));
            Stretch(panel.rectTransform);
            // The panel receives drags that start between chips.
            panel.raycastTarget = true;

            RectTransform viewport = Rect("Viewport", panel.transform);
            Stretch(viewport, 14, 0, 14, 0);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Rect("Content", viewport);
            content.anchorMin = Vector2.zero;
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            content.sizeDelta = Vector2.zero;
            var row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(row, 10, new RectOffset(0, 0, 10, 10));
            row.childForceExpandWidth = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.viewport = viewport;
            scroll.content = content;

            var contents = root.gameObject.AddComponent<SandwichContentsUI>();
            Wiring.Set(contents, ("cooking", cooking), ("itemContainer", content), ("itemPrefab", itemPrefab));
        }

        // ------------------------------------------------------------------ ingredients

        private static IngredientButtonUI BuildIngredientButtonPrefab()
        {
            Button button = MakeButton("IngredientButton", null, Cream);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(196, 206);

            Image icon = Picture("Icon", rect, "Ingredients/icon_pate");
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(116, 116));

            TMP_Text label = Label("Name", rect, "Ingredient", 27, Ink);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(1, 0);
            label.rectTransform.offsetMin = new Vector2(8, 18);
            label.rectTransform.offsetMax = new Vector2(-8, 82);
            AutoSize(label, 20, 27);

            Image stock = Panel("StockBadge", rect, Green);
            Place(stock.rectTransform, Vector2.one, new Vector2(-34, -24), new Vector2(68, 44));
            stock.pixelsPerUnitMultiplier = 2;
            TMP_Text stockText = Label("Stock", stock.transform, "0", 28, Color.white);
            Stretch(stockText.rectTransform);

            Image used = Panel("UsedBadge", rect, Orange);
            Place(used.rectTransform, new Vector2(0, 1), new Vector2(32, -24), new Vector2(64, 44));
            used.pixelsPerUnitMultiplier = 2;
            TMP_Text usedText = Label("Used", used.transform, "x1", 28, Color.white);
            Stretch(usedText.rectTransform);

            var dragHandle = button.gameObject.AddComponent<DragHandle>();
            var ui = button.gameObject.AddComponent<IngredientButtonUI>();
            Wiring.Set(ui, ("button", button), ("dragHandle", dragHandle), ("iconImage", icon), ("nameText", label), ("stockBadge", stock),
                ("stockText", stockText), ("usedBadge", used.gameObject), ("usedText", usedText));
            return SavePrefab(button.gameObject, "UI/IngredientButton").GetComponent<IngredientButtonUI>();
        }

        private static IngredientPanelUI BuildIngredientPanel(RectTransform root, IngredientCatalog catalog, CookingManager cooking,
            InventoryManager inventory, IngredientButtonUI prefab, Workspace workspace)
        {
            RectTransform gridRect = Rect("Grid", root);
            Stretch(gridRect);
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(196, 213);
            grid.spacing = new Vector2(12, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;

            var panel = root.gameObject.AddComponent<IngredientPanelUI>();
            Wiring.Set(panel, ("catalog", catalog), ("cooking", cooking), ("inventory", inventory),
                ("interaction", workspace.Interaction), ("drags", workspace.Drags),
                ("progression", workspace.Systems.transform.root.GetComponentInChildren<BusinessProgressionManager>()),
                ("buttonContainer", gridRect), ("buttonPrefab", prefab));
            return panel;
        }

        // ------------------------------------------------------------------ actions, toast, settings

        private static void BuildActionBar(RectTransform root, CookingManager cooking)
        {
            var row = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(row, 20, new RectOffset());

            Button reset = LabelledButton("ResetSandwichButton", root, Red, "Làm lại", "UI/icon_reset");
            Element(reset, 420, 0).flexibleWidth = 1;
            Button complete = LabelledButton("CompleteOrderButton", root, Green, "Giao bánh", "UI/icon_check");
            Element(complete, 520, 0).flexibleWidth = 1.3f;

            var bar = root.gameObject.AddComponent<ActionBarUI>();
            Wiring.Set(bar, ("cooking", cooking), ("resetButton", reset), ("completeButton", complete));
        }

        private static ToastUI BuildToast(RectTransform cookingArea)
        {
            RectTransform root = Rect("Toast", cookingArea);
            Place(root, new Vector2(0.5f, 1), new Vector2(0, 8), new Vector2(860, 96));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            Image panel = Panel("Panel", root, Green);
            Stretch(panel.rectTransform);
            TMP_Text text = Label("Message", root, "Message", 38, Color.white);
            Stretch(text.rectTransform, 28, 8, 28, 8);
            AutoSize(text, 26, 38);

            var toast = root.gameObject.AddComponent<ToastUI>();
            Wiring.Set(toast, ("group", group), ("background", panel), ("messageText", text));
            return toast;
        }

        private static void BuildSettings(RectTransform canvas, Button openButton, GameManager game,
            CookingInteractionManager interaction, ConfirmDialogUI confirm)
        {
            RectTransform root = Rect("Settings", canvas);
            Stretch(root);

            // Full-screen scrim: also blocks taps on the game behind the popup.
            var scrim = Rect("Popup", root).gameObject.AddComponent<Image>();
            scrim.color = new Color(0.12f, 0.05f, 0.02f, 0.7f);
            Stretch(scrim.rectTransform);

            Image window = Panel("Window", scrim.transform, Cream);
            Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, 866));
            window.raycastTarget = true;
            Outline(window.transform);

            TMP_Text title = Label("Title", window.transform, "Cài đặt", 60, Ink);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(560, 90));
            TMP_Text subtitle = Label("Subtitle", window.transform, "Bánh Mì Việt Nam", 34, Orange);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(760, 60));

            Button closeStall = LabelledButton("CloseStallButton", window.transform, Green, "Đóng quầy hôm nay", null);
            Place((RectTransform)closeStall.transform, new Vector2(0.5f, 1), new Vector2(0, -436), new Vector2(680, 130));
            Button restart = LabelledButton("RestartButton", window.transform, Red, "Chơi lại từ đầu", null);
            Place((RectTransform)restart.transform, new Vector2(0.5f, 1), new Vector2(0, -588), new Vector2(680, 130));
            Button close = LabelledButton("CloseButton", window.transform, Orange, "Tiếp tục làm bánh", null);
            Place((RectTransform)close.transform, new Vector2(0.5f, 1), new Vector2(0, -740), new Vector2(680, 130));

            var panel = root.gameObject.AddComponent<SettingsPanelUI>();
            Wiring.Set(panel, ("game", game), ("orders", game.transform.root.GetComponentInChildren<OrderManager>()),
                ("reputation", game.transform.root.GetComponentInChildren<ReputationManager>()), ("openButton", openButton), ("popup", scrim.gameObject),
                ("window", window.rectTransform), ("closeButton", close), ("interaction", interaction), ("confirm", confirm),
                ("restartButton", restart), ("closeStallButton", closeStall));
            scrim.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ UI helpers

        public static Sprite Sprite(string path)
        {
            string fullPath = "Assets/Art/" + path + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            return sprite != null ? sprite : throw new InvalidOperationException("Missing sprite " + fullPath);
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        private static Image Picture(string name, Transform parent, string sprite)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            // Decorative by default; only interactive graphics should cost raycasts.
            image.raycastTarget = false;
            return image;
        }

        private static Image Panel(string name, Transform parent, Color color)
        {
            Image image = Picture(name, parent, "UI/panel_round");
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private static void Outline(Transform parent)
        {
            Image image = Picture("Outline", parent, "UI/panel_outline");
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            Stretch(image.rectTransform);
        }

        private static Button MakeButton(string name, Transform parent, Color color)
        {
            Image image = Picture(name, parent, "UI/button");
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            AddButtonSound(button);
            return button;
        }

        private static Button LabelledButton(string name, Transform parent, Color color, string label, string icon)
        {
            Button button = MakeButton(name, parent, color);
            float left = 24;
            if (icon != null)
            {
                Image image = Picture("Icon", button.transform, icon);
                Place(image.rectTransform, new Vector2(0, 0.5f), new Vector2(66, 7), new Vector2(64, 64));
                left = 108;
            }
            TMP_Text text = Label("Label", button.transform, label, 46, Color.white);
            Stretch(text.rectTransform, left, 20, 24, 6);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(text, 30, 46);
            return button;
        }

        private static TMP_Text Label(string name, Transform parent, string content, float size, Color color)
        {
            var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static void AutoSize(TMP_Text text, float min, float max)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }

        private static void Configure(HorizontalOrVerticalLayoutGroup group, float spacing, RectOffset padding)
        {
            group.spacing = spacing;
            group.padding = padding;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = group is VerticalLayoutGroup;
            group.childForceExpandHeight = group is HorizontalLayoutGroup;
        }

        private static RectTransform Row(string name, Transform parent, float height, float flexible = 0)
        {
            RectTransform row = Rect(name, parent);
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleHeight = flexible;
            return row;
        }

        private static LayoutElement Element(Component target, float width, float height)
        {
            var element = target.gameObject.AddComponent<LayoutElement>();
            element.minWidth = width;
            element.preferredWidth = width;
            if (height > 0) element.preferredHeight = height;
            return element;
        }

        private static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Full-width strip measured down from the top of the parent.</summary>
        private static void TopStrip(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(34, -top - height);
            rect.offsetMax = new Vector2(-28, -top);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static GameObject SavePrefab(GameObject source, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, PrefabRoot + path + ".prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }

        private static GameObject Spawn(GameObject prefab, Transform parent)
        {
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        public static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }
}
