using TMPro;
using Object = UnityEngine.Object;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the interactive counter: bread, tools and stations.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        /// <summary>Systems the rest of the UI needs to connect to.</summary>
        private class Workspace
        {
            public SandwichView SandwichView;
            public CookingInteractionManager Interaction;
            public DragCoordinator Drags;
            public DragGhost Ghost;
            public RectTransform DragLayer;
            public GameObject Systems;
            public BreadToastingController Toasting;
            public IngredientPlacementController Placement;
            public DropHighlight BreadHighlight;
            public BreadSurface Bread;
            public RectTransform Sauce;
            public RectTransform Station;
            public RectTransform KnifeRest;
        }

        private static SandwichPiece BuildPiecePrefab()
        {
            Image image = Picture("SandwichPiece", null, "Ingredients/layer_pork");
            image.raycastTarget = true;
            var handle = image.gameObject.AddComponent<DragHandle>();
            var piece = image.gameObject.AddComponent<SandwichPiece>();
            Wiring.Set(piece, ("image", image), ("handle", handle));
            return SavePrefab(image.gameObject, "Ingredients/SandwichPiece").GetComponent<SandwichPiece>();
        }

        private static GameObject BuildSandwichPrefab()
        {
            RectTransform root = Rect("Sandwich", null);
            root.sizeDelta = new Vector2(900, 500);
            root.gameObject.AddComponent<CanvasGroup>();
            // Invisible grip: the empty bread itself can be picked up and carried to the oven.
            var grip = root.gameObject.AddComponent<Image>();
            grip.color = Color.clear;
            root.gameObject.AddComponent<DragHandle>();

            // Scaled vertically when the sandwich closes; the pivot sits on the front bread's lip.
            RectTransform open = Rect("OpenPart", root);
            Stretch(open);
            open.pivot = new Vector2(0.5f, 0.3f);
            Image back = Picture("BreadBack", open, "Bread/bread_back");
            Place(back.rectTransform, Middle, new Vector2(0, 65), new Vector2(900, 330));
            Image crumb = Picture("BreadCrumb", open, "Bread/bread_crumb");
            Place(crumb.rectTransform, Middle, new Vector2(0, 65), new Vector2(900, 330));

            RectTransform face = Rect("BreadFace", open);
            Place(face, Middle, new Vector2(0, 56), new Vector2(808, 248));
            face.gameObject.AddComponent<BreadSurface>();
            RectTransform pieces = Rect("Pieces", open);
            Place(pieces, Middle, new Vector2(0, 56), new Vector2(808, 248));
            // Sauce goes on top of the fillings, butter and pate below them.
            RectTransform sauce = Rect("Sauce", open);
            Place(sauce, Middle, new Vector2(0, 56), new Vector2(808, 248));

            Image front = Picture("BreadFront", root, "Bread/bread_front");
            Place(front.rectTransform, Middle, new Vector2(0, -170), new Vector2(900, 170));
            Image whole = Picture("BreadWhole", root, "Bread/bread_whole");
            Place(whole.rectTransform, Middle, new Vector2(0, -40), new Vector2(900, 250));
            Image top = Picture("BreadTop", root, "Bread/bread_top");
            Place(top.rectTransform, Middle, new Vector2(0, 5), new Vector2(900, 230));
            top.gameObject.SetActive(false);

            return SavePrefab(root.gameObject, "Bread/Sandwich");
        }

        private static Workspace BuildCookingArea(RectTransform root, RectTransform canvas, GameObject sandwichPrefab,
            SandwichPiece piecePrefab, CookingManager cooking, PrototypeDataBuilder.PrototypeData data)
        {
            var workspace = new Workspace();
            BuildDragLayer(canvas, workspace);

            // The counter runs past the row to the bottom of the screen, behind the lower panels.
            Image counter = Picture("Counter", root, "Environment/counter");
            counter.type = Image.Type.Sliced;
            Stretch(counter.rectTransform, -400, -1600, -400, 0);

            var systems = new GameObject("CookingInteraction");
            systems.transform.SetParent(cooking.transform.parent, false);
            workspace.Drags = AddSystem<DragCoordinator>(systems);
            var source = AddSystem<CookingSoundPlayer>(systems);
            source.GetComponent<AudioSource>().playOnAwake = false;
            Wiring.Set(source, "source", source.GetComponent<AudioSource>());
            workspace.Interaction = AddSystem<CookingInteractionManager>(systems);
            Wiring.Set(workspace.Interaction, ("cooking", cooking), ("drags", workspace.Drags), ("sounds", source));

            // ---- left: bread board
            RectTransform station = Rect("SandwichStation", root);
            Place(station, Middle, new Vector2(-166, 10), new Vector2(700, 510));
            Image board = Picture("CuttingBoard", station, "Bread/cutting_board");
            Place(board.rectTransform, Middle, new Vector2(0, -66), new Vector2(700, 256));
            TMP_Text hint = Label("EmptyHint", station, "Kéo bánh mì vào đây", 38, Ink);
            Place(hint.rectTransform, Middle, new Vector2(0, -70), new Vector2(640, 80));

            RectTransform holder = Rect("SandwichHolder", station);
            Place(holder, Middle, new Vector2(0, 16), new Vector2(900, 500));
            holder.localScale = Vector3.one * 0.75f;
            GameObject sandwich = Spawn(sandwichPrefab, holder);
            Place((RectTransform)sandwich.transform, Middle, Vector2.zero, new Vector2(900, 500));
            Transform open = sandwich.transform.Find("OpenPart");
            Transform face = open.Find("BreadFace");

            var view = root.gameObject.AddComponent<SandwichView>();
            Wiring.Set(view, ("sandwichRoot", sandwich.transform), ("sandwichGroup", sandwich.GetComponent<CanvasGroup>()),
                ("openPart", open), ("breadFront", sandwich.transform.Find("BreadFront").gameObject),
                ("breadWhole", sandwich.transform.Find("BreadWhole").gameObject),
                ("breadTop", sandwich.transform.Find("BreadTop")), ("emptyHint", hint.gameObject),
                ("crumbGraphic", open.Find("BreadCrumb").GetComponent<Image>()));
            Wiring.SetList(view, "crustGraphics", new Object[]
            {
                open.Find("BreadBack").GetComponent<Image>(), sandwich.transform.Find("BreadFront").GetComponent<Image>(),
                sandwich.transform.Find("BreadWhole").GetComponent<Image>(),
                sandwich.transform.Find("BreadTop").GetComponent<Image>()
            });
            workspace.SandwichView = view;

            // ---- mechanics
            DropHighlight breadHighlight = BuildHighlight("BreadHighlight", station, new Vector2(0, 58), new Vector2(660, 222));
            BreadToastingController toasting = BuildOven(root, station, systems, workspace, cooking, data.Toast,
                sandwich.GetComponent<DragHandle>());

            var placement = AddSystem<IngredientPlacementController>(systems);
            Wiring.Set(placement, ("cooking", cooking), ("interaction", workspace.Interaction), ("drags", workspace.Drags),
                ("toasting", toasting), ("ghost", workspace.Ghost), ("bread", face.GetComponent<BreadSurface>()),
                ("breadHighlight", breadHighlight), ("pieceContainer", open.Find("Pieces")), ("piecePrefab", piecePrefab));
            workspace.Toasting = toasting;
            workspace.Placement = placement;
            workspace.BreadHighlight = breadHighlight;
            workspace.Bread = face.GetComponent<BreadSurface>();
            workspace.Sauce = (RectTransform)open.Find("Sauce");
            workspace.Systems = systems;
            workspace.Station = station;
            return workspace;
        }

        private static BreadToastingController BuildOven(RectTransform root, RectTransform station, GameObject systems,
            Workspace workspace, CookingManager cooking, ToastSettings settings, DragHandle boardHandle)
        {
            Image body = Picture("Oven", root, "Environment/toaster_oven");
            Place(body.rectTransform, Middle, new Vector2(352, 150), new Vector2(320, 214));
            body.raycastTarget = true;
            var ovenHandle = body.gameObject.AddComponent<DragHandle>();

            // The window of the sprite is centred at (-27, 0).
            Image glow = Picture("Glow", body.transform, "UI/glow");
            glow.color = new Color(1f, 0.5f, 0.1f, 0.5f);
            Place(glow.rectTransform, Middle, new Vector2(-27, 0), new Vector2(216, 128));
            Image bread = Picture("Bread", body.transform, "Bread/bread_whole");
            Place(bread.rectTransform, Middle, new Vector2(-27, 0), new Vector2(196, 62));

            RectTransform bar = Rect("HeatingBar", root);
            Place(bar, Middle, new Vector2(352, 18), new Vector2(312, 40));
            Image barBack = Panel("Back", bar, Ink);
            Stretch(barBack.rectTransform, -6, -6, -6, -6);
            barBack.pixelsPerUnitMultiplier = 2;
            Image track = Solid("Track", bar, Hex(0xFFF0CF));
            Stretch(track.rectTransform);
            Image golden = Solid("GoldenZone", bar, Hex(0x5DBB4F));
            Image burnt = Solid("BurntZone", bar, Hex(0xD6453D));
            Image needle = Picture("Needle", bar, "UI/panel_round");
            needle.type = Image.Type.Sliced;
            needle.pixelsPerUnitMultiplier = 5;
            needle.color = Ink;
            needle.rectTransform.sizeDelta = new Vector2(16, 22);

            RectTransform smoke = Rect("Smoke", root);
            Place(smoke, Middle, new Vector2(325, 200), new Vector2(10, 10));
            var puffs = new Object[4];
            for (int i = 0; i < puffs.Length; i++)
            {
                Image puff = Picture("Puff" + i, smoke, "UI/circle");
                puff.color = new Color(0.25f, 0.22f, 0.2f, 0.6f);
                puff.rectTransform.sizeDelta = new Vector2(70, 70);
                puffs[i] = puff.rectTransform;
            }

            var view = body.gameObject.AddComponent<OvenView>();
            Wiring.Set(view, ("breadImage", bread), ("glow", glow), ("bar", bar.gameObject),
                ("goldenZone", golden.rectTransform), ("burntZone", burnt.rectTransform), ("needle", needle.rectTransform));
            Wiring.SetList(view, "smokePuffs", puffs);

            DropHighlight ovenHighlight = BuildHighlight("OvenHighlight", root, new Vector2(352, 150), new Vector2(344, 236));
            DropHighlight boardHighlight = BuildHighlight("BoardHighlight", station, new Vector2(0, -66), new Vector2(712, 270));

            var toasting = AddSystem<BreadToastingController>(systems);
            Wiring.Set(ovenHandle, "coordinator", workspace.Drags);
            Wiring.Set(boardHandle, "coordinator", workspace.Drags);
            Wiring.Set(toasting, ("cooking", cooking), ("interaction", workspace.Interaction), ("settings", settings),
                ("ghost", workspace.Ghost), ("view", workspace.SandwichView), ("boardHandle", boardHandle),
                ("boardZone", station), ("boardHighlight", boardHighlight), ("breadSprite", Sprite("Bread/bread_whole")),
                ("oven", view), ("ovenHandle", ovenHandle), ("ovenZone", body.rectTransform),
                ("ovenHighlight", ovenHighlight));
            return toasting;
        }

        /// <summary>Built after the ingredient panel, because the knife is dipped into its buttons.</summary>
        private static SpreadingController BuildSpreading(RectTransform root, Workspace workspace, CookingManager cooking,
            IngredientPanelUI panel, IngredientCatalog catalog)
        {
            Image slot = Panel("KnifeRest", root, new Color(0.24f, 0.11f, 0.05f, 0.45f));
            Place(slot.rectTransform, Middle, new Vector2(436, -82), new Vector2(150, 140));
            slot.raycastTarget = true;
            var handle = slot.gameObject.AddComponent<DragHandle>();
            workspace.KnifeRest = slot.rectTransform;
            Wiring.Set(handle, "coordinator", workspace.Drags);
            SetImmediate(handle);

            Image knife = Picture("ButterKnife", slot.transform, "Environment/knife_butter");
            knife.rectTransform.pivot = new Vector2(0.06f, 0.5f);
            Place(knife.rectTransform, Middle, new Vector2(-52, 44), new Vector2(300, 70));
            knife.rectTransform.localRotation = Quaternion.Euler(0, 0, -42);
            knife.rectTransform.localScale = Vector3.one * 0.5f;
            Image load = Picture("Load", knife.transform, "Environment/spread_blob");
            Place(load.rectTransform, new Vector2(0, 0.5f), new Vector2(62, 2), new Vector2(110, 58));

            var tool = slot.gameObject.AddComponent<KnifeTool>();
            Wiring.Set(tool, ("handle", handle), ("knife", knife.rectTransform), ("load", load),
                ("dragLayer", workspace.DragLayer));

            var layers = new System.Collections.Generic.List<Object>();
            foreach (string id in new[] { "butter", "pate", "mayonnaise" })
            {
                IngredientData ingredient = null;
                foreach (IngredientData item in catalog.Ingredients) if (item.Id == id) ingredient = item;
                RectTransform rect = Rect("Spread_" + id, id == "mayonnaise" ? workspace.Sauce : workspace.Bread.transform);
                Stretch(rect);
                var raw = rect.gameObject.AddComponent<RawImage>();
                raw.raycastTarget = false;
                var layer = rect.gameObject.AddComponent<SpreadLayer>();
                Wiring.Set(layer, ("image", raw), ("ingredient", ingredient), ("bread", workspace.Bread));
                layers.Add(layer);
            }

            var spreading = AddSystem<SpreadingController>(workspace.Systems);
            Wiring.Set(spreading, ("cooking", cooking), ("interaction", workspace.Interaction),
                ("toasting", workspace.Toasting), ("ingredientPanel", panel), ("ghost", workspace.Ghost), ("knife", tool),
                ("bread", workspace.Bread), ("breadHighlight", workspace.BreadHighlight));
            Wiring.SetList(spreading, "layers", layers);
            return spreading;
        }

        private static void SetImmediate(DragHandle handle)
        {
            var serialized = new UnityEditor.SerializedObject(handle);
            serialized.FindProperty("startImmediately").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image Solid(string name, Transform parent, Color color)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Full-screen layer above everything except popups, where carried objects are drawn.</summary>
        private static void BuildDragLayer(RectTransform canvas, Workspace workspace)
        {
            workspace.DragLayer = Rect("DragLayer", canvas);
            Stretch(workspace.DragLayer);
            Image ghostImage = Picture("Ghost", workspace.DragLayer, "Ingredients/layer_pork");
            workspace.Ghost = workspace.DragLayer.gameObject.AddComponent<DragGhost>();
            Wiring.Set(workspace.Ghost, ("layer", workspace.DragLayer), ("image", ghostImage));
        }

        private static DropHighlight BuildHighlight(string name, Transform parent, Vector2 position, Vector2 size)
        {
            Image outline = Picture(name, parent, "UI/highlight_ring");
            outline.type = Image.Type.Sliced;
            outline.fillCenter = false;
            Place(outline.rectTransform, Middle, position, size);
            var highlight = outline.gameObject.AddComponent<DropHighlight>();
            Wiring.Set(highlight, "outline", outline);
            return highlight;
        }
    }
}
