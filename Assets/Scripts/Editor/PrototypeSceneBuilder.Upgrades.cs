using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the shop upgrades: the system, its screen, the success message and the pictures in the scene.</summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Must run after the reputation was added. The users get their reference in ConnectUpgrades.</summary>
        private static ShopUpgradeManager AddUpgradeSystem(GameObject systems, GameManager game, PrototypeDataBuilder.PrototypeData data)
        {
            var upgrades = AddSystem<ShopUpgradeManager>(systems);
            Wiring.Set(upgrades, ("data", data.Progression), ("settings", data.Business), ("game", game),
                ("money", systems.GetComponentInChildren<MoneyManager>()),
                ("accounts", systems.GetComponentInChildren<DailyReportManager>()),
                ("reputation", systems.GetComponentInChildren<ReputationManager>()),
                ("progress", systems.GetComponentInChildren<GameProgress>()),
                ("progression", systems.GetComponentInChildren<BusinessProgressionManager>()));
            Wiring.Set(game, "upgrades", upgrades);
            Wiring.Set(systems.GetComponentInChildren<IngredientShopManager>(), "upgrades", upgrades);
            Wiring.Set(systems.GetComponentInChildren<ReputationEffects>(), "upgrades", upgrades);
            Wiring.Set(systems.GetComponentInChildren<RecipeUnlockManager>(), "upgrades", upgrades);
            return upgrades;
        }

        private static void ConnectUpgradesToCooking(ShopUpgradeManager upgrades, Workspace workspace, SpreadingController spreading,
            CucumberCuttingController cutting)
        {
            Wiring.Set(workspace.Toasting, "upgrades", upgrades);
            Wiring.Set(spreading, "upgrades", upgrades);
            Wiring.Set(cutting, "upgrades", upgrades);
            Wiring.Set(upgrades.transform.parent.GetComponentInChildren<OrderEvaluator>(), "upgrades", upgrades);
        }

        private static void BuildShopVisuals(ShopUpgradeManager upgrades, RectTransform canvas, RectTransform cookingArea,
            PrototypeDataBuilder.PrototypeData data)
        {
            // Stands on the edge of the counter, next to the customer.
            Image decoration = Picture("ShopDecoration", cookingArea, "Environment/decor_1");
            Place(decoration.rectTransform, new Vector2(1, 1), new Vector2(-170, 27), new Vector2(294, 56));
            decoration.enabled = false;
            // Behind everything that can be dragged, in front of the counter.
            decoration.transform.SetSiblingIndex(cookingArea.Find("Counter").GetSiblingIndex() + 1);

            var visuals = AddSystem<ShopVisuals>(upgrades.transform.parent.gameObject);
            Wiring.Set(visuals, ("upgrades", upgrades), ("background", canvas.Find("StreetBackground").GetComponent<Image>()),
                ("counter", cookingArea.Find("Counter").GetComponent<Image>()));
            UpgradeData Find(string id)
            {
                foreach (UpgradeData item in data.Progression.Upgrades) if (item.Id == id) return item;
                throw new ArgumentException("No upgrade " + id);
            }
            PrototypeQualityBuilder.Fill(visuals, "pictures", new[]
            {
                (Find("faster_oven"), cookingArea.Find("Oven").GetComponent<Image>(), false),
                (Find("decoration"), decoration, true)
            }, (item, value) =>
            {
                item.FindPropertyRelative("upgrade").objectReferenceValue = value.Item1;
                item.FindPropertyRelative("image").objectReferenceValue = value.Item2;
                item.FindPropertyRelative("hiddenAtStart").boolValue = value.Item3;
            });
        }

        private static UpgradeItemUI BuildUpgradeItemPrefab()
        {
            Image card = Panel("UpgradeItem", null, Color.white);
            card.rectTransform.sizeDelta = new Vector2(940, 344);
            Outline(card.transform);
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 344;
            element.preferredHeight = 344;
            Image icon = Picture("Icon", card.transform, "Shop/icon_sign");
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 1), new Vector2(120, -122), new Vector2(200, 190));
            Image locked = Picture("Lock", card.transform, "UI/icon_lock");
            Place(locked.rectTransform, new Vector2(0, 1), new Vector2(190, -190), new Vector2(72, 72));

            TMP_Text Line(string name, float left, float top, Vector2 size, float font, Color color, TextAlignmentOptions alignment)
            {
                TMP_Text text = Label(name, card.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(left + size.x / 2, -top - size.y / 2), size);
                text.alignment = alignment;
                AutoSize(text, 20, font);
                return text;
            }
            TMP_Text title = Line("UpgradeName", 238, 18, new Vector2(500, 56), 42, Ink, TextAlignmentOptions.Left);
            TMP_Text level = Line("UpgradeLevel", 744, 18, new Vector2(170, 56), 34, Orange, TextAlignmentOptions.Right);
            TMP_Text description = Line("Description", 238, 76, new Vector2(676, 46), 30, Ink, TextAlignmentOptions.Left);
            TMP_Text benefits = Line("Benefits", 238, 124, new Vector2(676, 92), 30, Green, TextAlignmentOptions.TopLeft);
            TMP_Text status = Line("UpgradeStatus", 40, 222, new Vector2(550, 106), 28, Green, TextAlignmentOptions.Left);
            Button buy = LabelledButton("BuyUpgradeButton", card.transform, Green, "0đ", null);
            Place((RectTransform)buy.transform, new Vector2(1, 0), new Vector2(-170, 70), new Vector2(290, 104));
            TMP_Text label = buy.GetComponentInChildren<TMP_Text>();
            AutoSize(label, 26, 40);

            var item = card.gameObject.AddComponent<UpgradeItemUI>();
            Wiring.Set(item, ("background", card), ("iconImage", icon), ("lockIcon", locked.gameObject), ("nameText", title),
                ("levelText", level), ("descriptionText", description), ("benefitsText", benefits), ("statusText", status),
                ("buyButton", buy), ("buyLabel", label));
            return SavePrefab(card.gameObject, "UI/UpgradeItem").GetComponent<UpgradeItemUI>();
        }

        private static ShopInfoUI BuildShopInfo(Transform window)
        {
            Image panel = Panel("ShopInfo", window, Color.white);
            Place(panel.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(940, 290));
            Outline(panel.transform);
            Image preview = Picture("ShopPreview", panel.transform, "Environment/food_cart");
            preview.preserveAspect = true;
            Place(preview.rectTransform, new Vector2(0, 0.5f), new Vector2(178, 0), new Vector2(320, 250));

            TMP_Text Line(string name, float left, float top, float width, float height, float font, Color color)
            {
                TMP_Text text = Label(name, panel.transform, "…", font, color);
                Place(text.rectTransform, new Vector2(0, 1), new Vector2(left + width / 2, -top - height / 2), new Vector2(width, height));
                text.alignment = TextAlignmentOptions.Left;
                AutoSize(text, 24, font);
                return text;
            }
            TMP_Text title = Line("ShopName", 356, 20, 556, 64, 50, Red);
            TMP_Text level = Line("ShopLevel", 356, 86, 556, 44, 32, Ink);
            Image star = Picture("ReputationIcon", panel.transform, "UI/icon_star");
            star.color = Hex(0xFFC23A);
            Place(star.rectTransform, new Vector2(0, 1), new Vector2(376, -164), new Vector2(42, 42));
            TMP_Text reputation = Line("ShopReputation", 404, 140, 236, 48, 32, Ink);
            Image coin = Picture("MoneyIcon", panel.transform, "UI/icon_coin");
            Place(coin.rectTransform, new Vector2(0, 1), new Vector2(664, -164), new Vector2(42, 42));
            TMP_Text balance = Line("UpgradeBalance", 692, 140, 226, 48, 34, Orange);
            RectTransform bar = ProgressBar("StageProgress", panel.transform, out RectTransform track);
            Place(track, new Vector2(0, 1), new Vector2(634, -234), new Vector2(556, 52));
            TMP_Text progress = Label("StageProgressText", track, "…", 30, Ink);
            Stretch(progress.rectTransform);

            var ui = panel.gameObject.AddComponent<ShopInfoUI>();
            Wiring.Set(ui, ("previewImage", preview), ("nameText", title), ("levelText", level), ("reputationText", reputation),
                ("balanceText", balance), ("progressBar", bar), ("progressText", progress));
            return ui;
        }

        private static UpgradeScreenUI BuildUpgrades(RectTransform canvas, GameObject systems, CookingInteractionManager interaction,
            ConfirmDialogUI confirm)
        {
            RectTransform backdrop = Screen("Upgrades", canvas, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("UpgradeWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(1000, 1770));
            Outline(window.transform);
            ShopInfoUI info = BuildShopInfo(window.transform);

            RectTransform tabRow = Rect("Tabs", window.transform);
            Place(tabRow, new Vector2(0.5f, 1), new Vector2(0, -376), new Vector2(940, 100));
            var row = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(row, 12, new RectOffset());
            var tabs = new Object[4];
            string[] names = { "Cơ sở", "Thiết bị", "Phục vụ", "Mở rộng" };
            for (int i = 0; i < tabs.Length; i++)
            {
                Button tab = LabelledButton("Tab_" + (UpgradeCategory)i, tabRow, Orange, names[i], null);
                AutoSize(tab.GetComponentInChildren<TMP_Text>(), 26, 38);
                Element(tab, 226, 0);
                tabs[i] = tab;
            }

            RectTransform area = Rect("UpgradeList", window.transform);
            Stretch(area, 30, 180, 30, 442);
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

            Button close = LabelledButton("CloseUpgradesButton", window.transform, Orange, "Quay lại", null);
            Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 102), new Vector2(620, 132));
            RectTransform toastArea = Rect("ToastArea", window.transform);
            Stretch(toastArea);
            ToastUI toast = BuildToast(toastArea);
            toast.name = "UpgradeToast";
            ((RectTransform)toast.transform).anchoredPosition = new Vector2(0, -85);

            var ui = host.gameObject.AddComponent<UpgradeScreenUI>();
            Wiring.Set(ui, ("upgrades", systems.GetComponentInChildren<ShopUpgradeManager>()),
                ("reputation", systems.GetComponentInChildren<ReputationManager>()), ("money", systems.GetComponentInChildren<MoneyManager>()),
                ("interaction", interaction), ("confirm", confirm), ("success", BuildUpgradeSuccess(host, interaction)), ("toast", toast),
                ("root", backdrop.gameObject), ("window", window.rectTransform), ("info", info), ("scroll", scroll),
                ("itemPrefab", BuildUpgradeItemPrefab()), ("closeButton", close));
            Wiring.SetList(ui, "tabs", tabs);
            backdrop.gameObject.SetActive(false);
            return ui;
        }

        private static UpgradeSuccessUI BuildUpgradeSuccess(RectTransform parent, CookingInteractionManager interaction)
        {
            RectTransform backdrop = Screen("UpgradeSuccess", parent, Scrim, out RectTransform content, out RectTransform host);
            backdrop.GetComponent<Image>().raycastTarget = true;
            Image window = Panel("SuccessWindow", content, Cream);
            Place(window.rectTransform, Middle, Vector2.zero, new Vector2(940, 1240));
            Outline(window.transform);
            var top = new Vector2(0.5f, 1);

            TMP_Text Text(string name, float y, float height, float font, Color color)
            {
                TMP_Text text = Label(name, window.transform, "…", font, color);
                Place(text.rectTransform, top, new Vector2(0, y), new Vector2(840, height));
                AutoSize(text, 26, font);
                return text;
            }
            TMP_Text title = Text("SuccessTitle", -92, 100, 68, Red);
            Image glow = Picture("Glow", window.transform, "UI/glow");
            glow.color = new Color(1f, 0.83f, 0.25f, 0.8f);
            Place(glow.rectTransform, top, new Vector2(0, -370), new Vector2(760, 560));
            Image preview = Picture("SuccessImage", window.transform, "Shop/stage_cart");
            preview.preserveAspect = true;
            Place(preview.rectTransform, top, new Vector2(0, -360), new Vector2(520, 380));
            TMP_Text upgradeName = Text("SuccessName", -616, 80, 60, Orange);
            TMP_Text level = Text("SuccessLevel", -690, 60, 42, Ink);
            Image note = Panel("BenefitCard", window.transform, Color.white);
            Place(note.rectTransform, top, new Vector2(0, -866), new Vector2(840, 260));
            TMP_Text benefits = Label("SuccessBenefits", note.transform, "…", 40, Green);
            Stretch(benefits.rectTransform, 30, 14, 30, 14);
            AutoSize(benefits, 26, 40);
            Button confirm = LabelledButton("SuccessContinueButton", window.transform, Green, "Tiếp tục", null);
            Place((RectTransform)confirm.transform, new Vector2(0.5f, 0), new Vector2(0, 126), new Vector2(620, 146));

            var ui = host.gameObject.AddComponent<UpgradeSuccessUI>();
            Wiring.Set(ui, ("interaction", interaction), ("root", backdrop.gameObject), ("window", window.rectTransform),
                ("glow", glow.rectTransform), ("titleText", title), ("previewImage", preview), ("nameText", upgradeName),
                ("levelText", level), ("benefitsText", benefits), ("continueButton", confirm));
            backdrop.gameObject.SetActive(false);
            return ui;
        }
    }
}
