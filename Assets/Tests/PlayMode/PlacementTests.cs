using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class PlacementTests : GameplayTestBase
    {
        [UnityTest]
        public IEnumerator Drop_PlacesPieceAtReleasePosition([Values] PointerKind kind)
        {
            UsePointer(kind);
            yield return PrepareBread();
            yield return DropOnBread("pork", -180, 20);
            yield return DropOnBread("pork", 150, -30);

            Assert.AreEqual(2, Cooking.Sandwich.GetCount(Ingredient("pork")));
            Assert.AreEqual(TestStock - 2, Inventory.GetQuantity(Ingredient("pork")));
            AssertNear(OnBread(-180, 20), Center(Placement.Pieces[0]));
            AssertNear(OnBread(150, -30), Center(Placement.Pieces[1]));
        }

        [UnityTest]
        public IEnumerator EveryPlaceableIngredient_CanBeDropped()
        {
            yield return PrepareBread();
            IngredientData[] placeable = Object.FindObjectsByType<IngredientButtonUI>(FindObjectsSortMode.None)
                .Select(button => button.Ingredient).Where(item => item.Handling == IngredientHandling.Place).ToArray();
            Assert.GreaterOrEqual(placeable.Length, 5);

            foreach (IngredientData item in placeable) yield return DropOnBread(item.Id);
            Assert.AreEqual(placeable.Length, Placement.Pieces.Count);
        }

        [UnityTest]
        public IEnumerator DropOutsideBread_PlacesNothingAndKeepsStock()
        {
            yield return PrepareBread();
            // The rectangle's corner is outside the rounded bread.
            yield return DropOnBread("pork", -400, 120);
            yield return Pointer.Drag(Center(Button("pork")), Center(GameObject.Find("OrderLine")));

            Assert.AreEqual(0, Placement.Pieces.Count);
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
        }

        [UnityTest]
        public IEnumerator PlacedPiece_CanBeMoved_AndDraggedOff([Values] PointerKind kind)
        {
            UsePointer(kind);
            yield return PrepareBread();
            yield return DropOnBread("cha_lua", -200);
            yield return DropOnBread("pork", 200);

            yield return Pointer.Drag(OnBread(-200, 0), OnBread(60, 10));
            Assert.AreEqual(2, Placement.Pieces.Count);
            Assert.AreEqual("cha_lua", Placement.Pieces.Last().Ingredient.Id, "A moved piece belongs on top");
            AssertNear(OnBread(60, 10), Center(Placement.Pieces.Last()));

            yield return Pointer.Drag(OnBread(200, 0), Center(GameObject.Find("OrderLine")));
            Assert.AreEqual(0, Cooking.Sandwich.GetCount(Ingredient("pork")));
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
            Assert.AreEqual(1, Placement.Pieces.Count);
        }

        [UnityTest]
        public IEnumerator SecondFinger_CannotStartAnotherDrag()
        {
            yield return PrepareBread();
            var second = new VirtualPointer(PointerKind.Touch, 2, Pointer);
            yield return Pointer.Press(Center(Button("pork")));
            yield return Pointer.MoveTo(OnBread(-100, 0));
            yield return second.Drag(Center(Button("chili")), OnBread(100, 0));
            yield return Pointer.Release();

            Assert.AreEqual(1, Placement.Pieces.Count);
            Assert.AreEqual("pork", Placement.Pieces[0].Ingredient.Id);
        }

        [UnityTest]
        public IEnumerator CancelledDrag_PutsAPlacedPieceBack()
        {
            yield return PrepareBread();
            yield return DropOnBread("pork");
            yield return Pointer.Press(OnBread(0, 0));
            yield return Pointer.MoveTo(OnBread(200, 0));
            Object.FindFirstObjectByType<DragCoordinator>().CancelActive();
            yield return Pointer.Release();
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(1, Placement.Pieces.Count);
            Assert.IsTrue(Placement.Pieces[0].Image.enabled);
            AssertNear(OnBread(0, 0), Center(Placement.Pieces[0]));
        }

        [UnityTest]
        public IEnumerator ContentsStrip_StillRemovesOnePortion()
        {
            yield return PrepareBread();
            yield return DropOnBread("pork", -150);
            yield return DropOnBread("pork", 150);
            yield return Tap("Item_pork");
            yield return null;

            Assert.AreEqual(1, Cooking.Sandwich.GetCount(Ingredient("pork")));
            Assert.AreEqual(1, Placement.Pieces.Count);
        }
    }
}
