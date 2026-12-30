using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the recipe system, the recipe book and the message about new recipes.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void AddRecipeSystem(GameObject systems, BusinessProgressionManager progression, OrderManager orders,
            GameManager game, GameProgress progress, MoneyManager money)
        {
            var recipes = AddSystem<RecipeUnlockManager>(systems);
            Wiring.Set(recipes, ("progression", progression), ("reputation", systems.GetComponentInChildren<ReputationManager>()),
                ("orders", orders), ("game", game), ("progress", progress), ("money", money));
            Wiring.Set(orders, "recipeBook", recipes);
        }

        /// <summary>A round red counter on the corner of a button that opens the book.</summary>
        private static void ConnectBookButton(Button button, RecipeUnlockManager recipes, RecipeBookUI book, Vector2 badgePosition)
        {
            Image badge = Picture("NewRecipesBadge", button.transform, "UI/circle");
            badge.color = Red;
            Place(badge.rectTransform, Vector2.one, badgePosition, new Vector2(44, 44));
            TMP_Text count = Label("Count", badge.transform, "0", 28, Color.white);
            Stretch(count.rectTransform);
            var ui = button.gameObject.AddComponent<RecipeBookButtonUI>();
            Wiring.Set(ui, ("recipes", recipes), ("book", book), ("button", button), ("badge", badge.gameObject), ("countText", count));
        }

        private static void BuildBookButtons(RectTransform reputationRow, RectTransform canvas, GameObject systems, RecipeBookUI book)
        {
            var recipes = systems.GetComponentInChildren<RecipeUnlockManager>();
            ((RectTransform)reputationRow.Find("ReputationButton")).offsetMax = new Vector2(-126, 0);
            Button kitchen = MakeButton("RecipeBookButton", reputationRow, Orange);
            var rect = (RectTransform)kitchen.transform;
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-116, -10);
            rect.offsetMax = new Vector2(0, 4);
            // The strip is low, so fingers may also hit a little above and below it.
            ((Image)kitchen.targetGraphic).raycastPadding = new Vector4(-4, -22, -10, -4);
            Place(Picture("Icon", kitchen.transform, "UI/icon_recipes").rectTransform, Middle, new Vector2(0, 5), new Vector2(60, 60));
            ConnectBookButton(kitchen, recipes, book, new Vector2(-10, -8));

            Transform header = canvas.Find("Shop/Window/SafeArea/Content/Header");
            Stretch((RectTransform)header.Find("ShopTitle"), 8, 0, 548, 0);
            Button market = MakeButton("ShopRecipeBookButton", header, Orange);
            Place((RectTransform)market.transform, new Vector2(1, 0.5f), new Vector2(-476, 0), new Vector2(116, 112));
            Place(Picture("Icon", market.transform, "UI/icon_recipes").rectTransform, Middle, new Vector2(0, 5), new Vector2(78, 78));
            ConnectBookButton(market, recipes, book, new Vector2(-10, -10));
            // Messages of the shop stay on top.
            header.Find("ShopToast").SetAsLastSibling();
        }

        private static RecipeBookUI BuildRecipeBook(RectTransform canvas, GameObject systems, CookingInteractionManager interaction,
            PrototypeDataBuilder.PrototypeData data)
        {
            RectTransform backdrop = Screen("RecipeBook", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("Book", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1770));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            RectTransform listView = Rect("ListView", window.transform);
            Stretch(listView);
            TMP_Text title = Label("BookTitle", listView, "Sổ công thức", 62, Red);
            Place(title.rectTransform, top, new Vector2(0, -72), new Vector2(880, 84));
            TMP_Text count = Label("BookCount", listView, "Đã mở 3/8 món", 38, Orange);
            Place(count.rectTransform, top, new Vector2(0, -140), new Vector2(880, 54));
            RectTransform area = Rect("Recipes", listView);
            Stretch(area, 30, 196, 30, 180);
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

            RecipePageUI page = BuildRecipePage(window.transform, data);
            Button back = LabelledButton("BookBackButton", window.transform, Orange, "Đóng sổ", null);
            Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0, 102), new Vector2(620, 132));

            var ui = host.gameObject.AddComponent<RecipeBookUI>();
            Wiring.Set(ui, ("recipes", systems.GetComponentInChildren<RecipeUnlockManager>()), ("interaction", interaction),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("listView", listView.gameObject), ("countText", count),
                ("scroll", scroll), ("cardPrefab", BuildRecipeCardPrefab()), ("page", page), ("backButton", back),
                ("backLabel", back.GetComponentInChildren<TMP_Text>()));
            page.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        private static RecipeCardUI BuildRecipeCardPrefab()
        {
            Image card = Panel("RecipeCard", null, Color.white);
            card.raycastTarget = true;
            card.rectTransform.sizeDelta = new Vector2(940, 196);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 196;
            element.preferredHeight = 196;
            var button = card.gameObject.AddComponent<Button>();
            AddButtonSound(button);
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Image icon = Picture("Icon", card.transform, "Recipes/recipe_classic");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(138, 0), new Vector2(236, 162));
            Image locked = Picture("Lock", card.transform, "UI/icon_lock");
            Place(locked.rectTransform, new Vector2(0, 0.5f), new Vector2(138, 0), new Vector2(84, 84));

            TMP_Text Line(string name, Vector2 position, Vector2 size, float font, Color color)
            {
                TMP_Text text = Label(name, card.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(276 + size.x / 2, position.y), size);
                text.rectTransform.anchoredPosition += new Vector2(position.x, 0);
                text.alignment = TextAlignmentOptions.Left;
                AutoSize(text, 22, font);
                return text;
            }
            TMP_Text title = Line("RecipeName", new Vector2(0, -42), new Vector2(510, 56), 42, Ink);
            TMP_Text price = Line("RecipePrice", new Vector2(0, -92), new Vector2(210, 44), 34, Orange);
            var stars = new Object[3];
            for (int i = 0; i < stars.Length; i++)
            {
                Image star = Picture("Star" + i, card.transform, "UI/icon_star");
                Place(star.rectTransform, new Vector2(0, 1), new Vector2(520 + i * 46, -92), new Vector2(42, 42));
                stars[i] = star;
            }
            TMP_Text status = Line("RecipeStatus", new Vector2(0, -146), new Vector2(370, 48), 32, Green);
            RectTransform bar = ProgressBar("RecipeProgress", card.transform, out RectTransform track);
            Place(track, new Vector2(1, 1), new Vector2(-152, -146), new Vector2(256, 42));
            TMP_Text progress = Label("RecipeProgressText", track, "0/0", 28, Ink);
            Stretch(progress.rectTransform);
            Image fresh = Panel("NewBadge", card.transform, Red);
            fresh.pixelsPerUnitMultiplier = 2;
            Place(fresh.rectTransform, Vector2.one, new Vector2(-74, -42), new Vector2(104, 50));
            TMP_Text freshText = Label("Label", fresh.transform, "Mới", 32, Color.white);
            Stretch(freshText.rectTransform);

            var ui = card.gameObject.AddComponent<RecipeCardUI>();
            Wiring.Set(ui, ("button", button), ("iconImage", icon), ("lockIcon", locked.gameObject), ("newBadge", fresh.gameObject),
                ("nameText", title), ("priceText", price), ("statusText", status), ("progressRoot", track.gameObject),
                ("progressBar", bar), ("progressText", progress));
            Wiring.SetList(ui, "difficultyStars", stars);
            return SavePrefab(card.gameObject, "UI/RecipeCard").GetComponent<RecipeCardUI>();
        }

        private static RecipePageUI BuildRecipePage(Transform window, PrototypeDataBuilder.PrototypeData data)
        {
            RectTransform root = Rect("RecipePage", window);
            Stretch(root);
            var top = new Vector2(0.5f, 1);

            TMP_Text Text(string name, float y, Vector2 size, float font, Color color, TextAlignmentOptions alignment)
            {
                TMP_Text text = Label(name, root, "…", font, color);
                Place(text.rectTransform, top, new Vector2(0, y), size);
                text.alignment = alignment;
                AutoSize(text, 22, font);
                return text;
            }

            Image preview = Picture("RecipePreview", root, "Recipes/recipe_classic");
            preview.preserveAspect = true;
            Place(preview.rectTransform, top, new Vector2(0, -192), new Vector2(480, 328));
            Image locked = Picture("RecipePageLock", root, "UI/icon_lock");
            Place(locked.rectTransform, top, new Vector2(0, -196), new Vector2(150, 150));
            TMP_Text title = Text("RecipePageName", -396, new Vector2(900, 72), 58, Red, TextAlignmentOptions.Center);
            TMP_Text description = Text("RecipePageDescription", -464, new Vector2(900, 52), 34, Ink, TextAlignmentOptions.Center);
            TMP_Text facts = Text("RecipePageFacts", -518, new Vector2(900, 44), 30, Orange, TextAlignmentOptions.Center);

            Text("IngredientsCaption", -576, new Vector2(900, 54), 40, Green, TextAlignmentOptions.Center).text = "Nguyên liệu";
            RectTransform grid = Rect("RecipeIngredients", root);
            Place(grid, top, new Vector2(0, -762), new Vector2(930, 312));
            var cells = grid.gameObject.AddComponent<GridLayoutGroup>();
            cells.cellSize = new Vector2(178, 150);
            cells.spacing = new Vector2(10, 10);
            cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            cells.constraintCount = 5;
            cells.childAlignment = TextAnchor.UpperCenter;
            var ingredients = new Object[10];
            for (int i = 0; i < ingredients.Length; i++) ingredients[i] = BuildRecipeIngredient(grid, i);

            Text("StepsCaption", -950, new Vector2(900, 54), 40, Green, TextAlignmentOptions.Center).text = "Cách làm";
            TMP_Text steps = Text("RecipeSteps", -1124, new Vector2(900, 288), 34, Ink, TextAlignmentOptions.TopLeft);
            TMP_Text unlockTitle = Text("UnlockCaption", -1304, new Vector2(900, 54), 40, Green, TextAlignmentOptions.Center);
            TMP_Text unlock = Text("UnlockRequirements", -1424, new Vector2(900, 180), 34, Ink, TextAlignmentOptions.Top);

            var page = root.gameObject.AddComponent<RecipePageUI>();
            Wiring.Set(page, ("catalog", data.Catalog), ("previewImage", preview), ("lockIcon", locked.gameObject), ("nameText", title),
                ("descriptionText", description), ("factsText", facts), ("stepsText", steps), ("unlockTitle", unlockTitle),
                ("unlockText", unlock));
            Wiring.SetList(page, "ingredients", ingredients);
            return page;
        }

        private static RecipeIngredientUI BuildRecipeIngredient(Transform parent, int index)
        {
            Image cell = Panel("RecipeIngredient" + index, parent, Color.white);
            Image icon = Picture("Icon", cell.transform, "Ingredients/icon_pate");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(76, 76));
            TMP_Text title = Label("Name", cell.transform, "…", 26, Ink);
            Place(title.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 51), new Vector2(166, 34));
            AutoSize(title, 17, 26);
            TMP_Text quantity = Label("Quantity", cell.transform, "x1", 28, Orange);
            Place(quantity.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 21), new Vector2(166, 34));
            AutoSize(quantity, 20, 28);
            var ui = cell.gameObject.AddComponent<RecipeIngredientUI>();
            Wiring.Set(ui, ("iconImage", icon), ("nameText", title), ("quantityText", quantity));
            return ui;
        }

        private static void BuildRecipeUnlocked(RectTransform canvas, GameManager game, GameObject systems,
            CookingInteractionManager interaction)
        {
            RectTransform backdrop = Screen("RecipeUnlocked", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("NewRecipe", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(940, 1330));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text Text(string name, string sample, float y, float height, float font, Color color)
            {
                TMP_Text text = Label(name, window.transform, sample, font, color);
                Place(text.rectTransform, top, new Vector2(0, y), new Vector2(840, height));
                AutoSize(text, 26, font);
                return text;
            }
            Text("NewRecipeTitle", "Công thức mới!", -92, 100, 72, Red);
            Image glow = Picture("Glow", window.transform, "UI/glow");
            glow.color = new Color(1f, 0.83f, 0.25f, 0.8f);
            Place(glow.rectTransform, top, new Vector2(0, -370), new Vector2(760, 560));
            Image preview = Picture("NewRecipeImage", window.transform, "Recipes/recipe_special");
            preview.preserveAspect = true;
            Place(preview.rectTransform, top, new Vector2(0, -370), new Vector2(600, 410));
            TMP_Text title = Text("NewRecipeName", "Bánh mì đặc biệt", -640, 90, 66, Orange);
            TMP_Text description = Text("NewRecipeDescription", "…", -740, 100, 40, Ink);
            TMP_Text price = Text("NewRecipePrice", "Giá bán: 0đ", -826, 60, 44, Green);
            Image note = Panel("NoteCard", window.transform, Color.white);
            Place(note.rectTransform, top, new Vector2(0, -962), new Vector2(840, 176));
            TMP_Text noteText = Label("NewRecipeNote", note.transform, "…", 38, Ink);
            Stretch(noteText.rectTransform, 30, 14, 30, 14);
            AutoSize(noteText, 26, 38);
            Button confirm = LabelledButton("NewRecipeButton", window.transform, Green, "Tuyệt vời!", null);
            Place((RectTransform)confirm.transform, new Vector2(0.5f, 0), new Vector2(0, 126), new Vector2(620, 146));

            var ui = host.gameObject.AddComponent<RecipeUnlockedUI>();
            Wiring.Set(ui, ("recipes", systems.GetComponentInChildren<RecipeUnlockManager>()), ("game", game),
                ("levelUp", canvas.GetComponentInChildren<ReputationLevelUpUI>(true)), ("interaction", interaction),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("glow", glow.rectTransform), ("previewImage", preview),
                ("nameText", title), ("descriptionText", description), ("priceText", price), ("noteText", noteText),
                ("confirmButton", confirm));
            backdrop.gameObject.SetActive(false);
        }
    }
}
