using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Builds the cutting board, the slice bowl and the station switch.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static CucumberSlice BuildSlicePrefab()
        {
            RectTransform root = Rect("CucumberSlice", null);
            root.sizeDelta = new Vector2(76, 76);
            Image rim = Picture("Rim", root, "Ingredients/layer_cucumber");
            rim.color = Hex(0x4E8F45);
            Place(rim.rectTransform, Middle, Vector2.zero, new Vector2(76, 76));
            Image face = Picture("Face", root, "Ingredients/layer_cucumber");
            Stretch(face.rectTransform);
            var slice = root.gameObject.AddComponent<CucumberSlice>();
            Wiring.Set(slice, ("rect", root), ("rim", rim.rectTransform));
            return SavePrefab(root.gameObject, "Ingredients/CucumberSlice").GetComponent<CucumberSlice>();
        }

        private static CucumberCuttingController BuildCutting(RectTransform root, Workspace workspace, CookingManager cooking,
            InventoryManager inventory, GameManager game, CuttingSettings settings, IngredientData slice,
            CucumberSlice slicePrefab)
        {
            // ---- board
            RectTransform station = Rect("CuttingStation", root);
            Place(station, Middle, new Vector2(-166, 10), new Vector2(700, 510));
            station.SetSiblingIndex(workspace.Station.GetSiblingIndex() + 1);
            var stationGroup = station.gameObject.AddComponent<CanvasGroup>();
            var grip = station.gameObject.AddComponent<Image>();
            grip.color = Color.clear;
            var boardHandle = station.gameObject.AddComponent<DragHandle>();
            Wiring.Set(boardHandle, "coordinator", workspace.Drags);
            SetImmediate(boardHandle);

            Image board = Picture("CuttingBoard", station, "Bread/cutting_board");
            Place(board.rectTransform, Middle, new Vector2(0, -20), new Vector2(700, 340));
            TMP_Text hint = Label("EmptyHint", station, "Kéo dưa leo vào đây", 38, Ink);
            Place(hint.rectTransform, Middle, new Vector2(0, -10), new Vector2(640, 80));

            Image body = Picture("Cucumber", station, "Ingredients/cucumber_whole");
            Place(body.rectTransform, Middle, new Vector2(0, -20), new Vector2(580, 120));
            body.type = Image.Type.Filled;
            body.fillMethod = Image.FillMethod.Horizontal;
            body.fillOrigin = (int)Image.OriginHorizontal.Left;
            Image face = Picture("CutFace", body.transform, "Ingredients/cucumber_face");
            Place(face.rectTransform, Middle, Vector2.zero, new Vector2(52, 114));
            Image guide = Picture("CutGuide", body.transform, "Environment/cut_guide");
            Place(guide.rectTransform, Middle, Vector2.zero, new Vector2(14, 190));
            TMP_Text feedback = Label("CutFeedback", station, "Tốt lắm!", 46, Ink);
            Place(feedback.rectTransform, Middle, new Vector2(0, 182), new Vector2(600, 70));

            var view = station.gameObject.AddComponent<CucumberView>();
            Wiring.Set(view, ("body", body), ("face", face.rectTransform), ("guide", guide.rectTransform),
                ("feedback", feedback), ("emptyHint", hint.gameObject));
            DropHighlight highlight = BuildHighlight("CuttingHighlight", station, new Vector2(0, -20), new Vector2(712, 352));

            // ---- knife, in the same spot as the butter knife
            Image slot = Panel("ChefKnifeRest", root, new Color(0.24f, 0.11f, 0.05f, 0.45f));
            Place(slot.rectTransform, Middle, new Vector2(436, -82), new Vector2(150, 140));
            slot.raycastTarget = true;
            var slotGroup = slot.gameObject.AddComponent<CanvasGroup>();
            var knifeHandle = slot.gameObject.AddComponent<DragHandle>();
            Wiring.Set(knifeHandle, "coordinator", workspace.Drags);
            SetImmediate(knifeHandle);
            Image blade = Picture("ChefKnife", slot.transform, "Environment/knife_chef");
            blade.rectTransform.pivot = new Vector2(0.06f, 0.5f);
            Place(blade.rectTransform, Middle, new Vector2(-54, 46), new Vector2(330, 96));
            blade.rectTransform.localRotation = Quaternion.Euler(0, 0, -42);
            blade.rectTransform.localScale = Vector3.one * 0.46f;
            var knife = slot.gameObject.AddComponent<KnifeTool>();
            Wiring.Set(knife, ("handle", knifeHandle), ("knife", blade.rectTransform), ("dragLayer", workspace.DragLayer),
                ("carriedAngle", -62f), ("carriedScale", 1f));

            // ---- bowl
            Image bowlImage = Picture("SliceBowl", root, "Environment/slice_bowl");
            Place(bowlImage.rectTransform, Middle, new Vector2(272, -88), new Vector2(170, 120));
            bowlImage.raycastTarget = true;
            var bowlHandle = bowlImage.gameObject.AddComponent<DragHandle>();
            Wiring.Set(bowlHandle, "coordinator", workspace.Drags);
            RectTransform pile = Rect("Slices", bowlImage.transform);
            Place(pile, Middle, new Vector2(0, 26), new Vector2(120, 60));
            Image badge = Panel("CountBadge", bowlImage.transform, Green);
            Place(badge.rectTransform, Middle, new Vector2(52, -40), new Vector2(82, 46));
            TMP_Text count = Label("Count", badge.transform, "x0", 32, Color.white);
            Stretch(count.rectTransform);
            var bowl = bowlImage.gameObject.AddComponent<SliceBowl>();
            Wiring.Set(bowl, ("inventory", inventory), ("cooking", cooking), ("interaction", workspace.Interaction),
                ("sliceIngredient", slice), ("settings", settings), ("handle", bowlHandle), ("container", pile),
                ("slicePrefab", slicePrefab), ("countLabel", count));

            // ---- station switch
            Button toggle = LabelledButton("StationButton", root, Orange, "Thớt", null);
            Place((RectTransform)toggle.transform, Middle, new Vector2(352, -212), new Vector2(320, 92));
            var switcher = AddSystem<StationSwitcher>(workspace.Systems);
            Wiring.Set(switcher, ("interaction", workspace.Interaction), ("cooking", cooking), ("button", toggle),
                ("label", toggle.GetComponentInChildren<TMP_Text>()));
            Wiring.SetList(switcher, "sandwichGroups", new Object[]
            {
                workspace.Station.gameObject.AddComponent<CanvasGroup>(),
                workspace.KnifeRest.gameObject.AddComponent<CanvasGroup>()
            });
            Wiring.SetList(switcher, "cuttingGroups", new Object[] { stationGroup, slotGroup });

            var cutting = AddSystem<CucumberCuttingController>(workspace.Systems);
            Wiring.Set(cutting, ("game", game), ("cooking", cooking), ("inventory", inventory),
                ("interaction", workspace.Interaction), ("settings", settings), ("ghost", workspace.Ghost), ("view", view),
                ("bowl", bowl), ("knife", knife), ("boardHandle", boardHandle), ("boardZone", station),
                ("boardHighlight", highlight), ("wholeSprite", Sprite("Ingredients/cucumber_whole")));
            return cutting;
        }
    }
}
