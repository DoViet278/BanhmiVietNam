using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>Features of the first prototype that must keep working.</summary>
    public class GameplaySceneTests : GameplayTestBase
    {
        [UnityTest]
        public IEnumerator TappingAnIngredient_GivesAHintInsteadOfPlacingIt([Values] PointerKind kind)
        {
            UsePointer(kind);
            yield return PrepareBread();
            Assert.AreEqual(10, Object.FindObjectsByType<IngredientButtonUI>(FindObjectsSortMode.None).Length);
            yield return Pointer.Tap(Center(Button("pork")));

            Assert.AreEqual(0, Cooking.Sandwich.FillingCount);
            StringAssert.Contains("Kéo", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator EmptyStock_ShowsOutAndBlocksDragging()
        {
            yield return PrepareBread();
            IngredientButtonUI chili = Button("chili");
            Inventory.TryConsume(chili.Ingredient, Inventory.GetQuantity(chili.Ingredient));
            yield return DropOnBread("chili");

            Assert.AreEqual(0, Cooking.Sandwich.GetCount(chili.Ingredient));
            Assert.AreEqual("Hết", chili.transform.Find("StockBadge/Stock").GetComponent<TMP_Text>().text);
            StringAssert.Contains("Hết ớt", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator Reset_ClearsFillingsAndReturnsStock()
        {
            yield return PrepareBread();
            yield return DropOnBread("pork", -100);
            yield return DropOnBread("pork", 100);
            yield return Tap("ResetSandwichButton");
            yield return null;

            Assert.AreEqual(0, Placement.Pieces.Count);
            Assert.AreEqual(TestStock, Inventory.GetQuantity(Ingredient("pork")));
            Assert.IsTrue(Cooking.Sandwich.HasBread);
        }

        [UnityTest]
        public IEnumerator CompleteOrder_PaysCountsCustomerAndStartsTheNextOrder()
        {
            string firstOrder = TextOf("OrderLine");
            int balance = Money.Balance;
            yield return PrepareBread();
            yield return DropOnBread("pork");
            yield return Tap("CompleteOrderButton");
            Assert.IsTrue(Cooking.IsLocked);
            yield return DropOnBread("chili");
            Assert.AreEqual(0, Cooking.Sandwich.GetCount(Ingredient("chili")), "No cooking while serving");

            yield return ContinueToNext();
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Cooking.IsLocked);
            Assert.AreEqual(1, Progress.CustomersServed);
            Assert.Greater(Money.Balance, balance);
            Assert.AreNotEqual(firstOrder, TextOf("OrderLine"));

            yield return PrepareBread();
            yield return DropOnBread("cha_lua");
            Assert.AreEqual(1, Cooking.Sandwich.FillingCount, "The next order must be playable");
        }

        [UnityTest]
        public IEnumerator Settings_RestartWhileServing_StartsCleanly()
        {
            yield return PrepareBread();
            yield return DropOnBread("pork");
            yield return Tap("CompleteOrderButton");
            yield return new WaitForSeconds(0.3f);
            yield return Tap("SettingsButton");
            yield return new WaitForSeconds(0.3f);
            yield return Tap("RestartButton");
            yield return new WaitForSeconds(0.3f);
            yield return Tap("ConfirmButton");
            yield return null;
            Assert.AreEqual(TutorialStage.Welcome, Tutorial.Stage);
            Assert.AreEqual(GamePhase.Preparing, Game.Phase);
            Assert.AreEqual(0, Inventory.GetQuantity(Ingredient("baguette")));
            yield return StartState();
            yield return new WaitForSeconds(1.5f);

            Assert.IsFalse(Cooking.IsLocked);
            Assert.AreEqual(0, Progress.CustomersServed);
            Assert.AreEqual(0, Cooking.Sandwich.FillingCount);
            yield return PrepareBread();
            yield return DropOnBread("pork");
            Assert.AreEqual(1, Cooking.Sandwich.FillingCount);
        }

    }
}
