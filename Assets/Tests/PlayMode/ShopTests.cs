using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>The shop as a new player finds it: starting money, empty pantry.</summary>
    public class ShopTests : GameplayTestBase
    {
        private IngredientShopManager shop;
        private int startMoney;

        protected override IEnumerator StartState()
        {
            Tutorial.Skip();
            shop = Object.FindFirstObjectByType<IngredientShopManager>();
            startMoney = Money.Balance;
            yield return new WaitForSeconds(0.4f);
        }

        private static ShopItemUI Item(string id) => Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None)
            .First(item => item.Ingredient.Id == id);

        private int Owned(string id) => Inventory.GetQuantity(shop.Ingredients.First(item => item.Id == id));

        private IEnumerator TapPlus(string id) => Pointer.Tap(Center(Item(id).PlusButton));

        [UnityTest]
        public IEnumerator BuyingIngredients_CostsMoneyAndFillsTheInventory([Values] PointerKind kind)
        {
            UsePointer(kind);
            Assert.AreEqual(10, Object.FindObjectsByType<ShopItemUI>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, Owned("baguette"), "A new player owns nothing");
            yield return TapPlus("baguette");
            yield return TapPlus("baguette");
            yield return TapPlus("pork");
            yield return Pointer.Tap(Center(Item("baguette").transform.Find("MinusButton")));
            int cost = Item("baguette").Ingredient.PurchasePrice + Item("pork").Ingredient.PurchasePrice;
            StringAssert.Contains(MoneyFormat.Vnd(cost), TextOf("CartTotal"));
            Assert.AreEqual(startMoney, Money.Balance, "Nothing is paid before confirming");

            yield return Tap("BuyButton");
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains(MoneyFormat.Vnd(cost), TextOf("QuestionText"));
            Assert.AreEqual(startMoney, Money.Balance);
            yield return Tap("ConfirmButton");
            yield return null;

            Assert.AreEqual(startMoney - cost, Money.Balance);
            Assert.AreEqual(1, Owned("baguette"));
            Assert.AreEqual(1, Owned("pork"));
            Assert.AreEqual(MoneyFormat.Vnd(Money.Balance), TextOf("ShopBalance"));
            Assert.IsTrue(shop.Cart.IsEmpty);
        }

        [UnityTest]
        public IEnumerator TooExpensive_IsRefusedWithAWarning()
        {
            shop.Cart.Add(Item("cucumber").Ingredient, 30);
            yield return null;
            StringAssert.Contains("Còn thiếu", TextOf("MoneyLeft"));
            yield return Tap("BuyButton");
            yield return null;

            StringAssert.Contains("Không đủ tiền", TextOf("ShopToast/Message"));
            Assert.IsNull(GameObject.Find("Question"));
            Assert.AreEqual(PurchaseResult.NotEnoughMoney, shop.Purchase());
            Assert.AreEqual(startMoney, Money.Balance);
            Assert.AreEqual(0, Owned("cucumber"));
        }

        [UnityTest]
        public IEnumerator CancelledPurchase_ChangesNothing()
        {
            yield return TapPlus("pate");
            yield return Tap("BuyButton");
            yield return new WaitForSeconds(0.3f);
            yield return Tap("CancelButton");
            yield return null;
            Assert.AreEqual(startMoney, Money.Balance);
            Assert.AreEqual(1, shop.Cart.ItemCount);
        }

        [UnityTest]
        public IEnumerator HoldingPlus_KeepsAdding()
        {
            yield return Pointer.Press(Center(Item("chili").PlusButton));
            yield return new WaitForSeconds(1f);
            yield return Pointer.Release();
            int quantity = shop.Cart.ItemCount;
            Assert.Greater(quantity, 3);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(quantity, shop.Cart.ItemCount, "Releasing stops it");
        }

        [UnityTest]
        public IEnumerator StallOnlyOpensWithSomethingToSell()
        {
            yield return Tap("LeaveShopButton");
            Assert.AreEqual(GamePhase.Preparing, Game.Phase);
            StringAssert.Contains("Hãy mua bánh mì", TextOf("ShopToast/Message"));
        }

        [UnityTest]
        public IEnumerator ShoppingList_IsAffordableAndCoversTheWholeDay()
        {
            yield return Tap("ShoppingListButton");
            Assert.Greater(shop.Cart.ItemCount, 0);
            Assert.LessOrEqual(shop.Cart.Total, startMoney);
            Debug.Log($"DAY1 list {shop.Cart.Total}: " +
                string.Join(", ", shop.Cart.Items.Select(item => $"{item.Key.Id} {item.Value}")));
            int items = shop.Cart.ItemCount;
            yield return Tap("ShoppingListButton");
            Assert.AreEqual(items, shop.Cart.ItemCount, "Asking twice must not buy twice");

            Assert.AreEqual(PurchaseResult.Success, shop.Purchase());
            var orders = Object.FindFirstObjectByType<OrderManager>();
            Assert.AreEqual(Game.CustomersPerDay, Owned("baguette"));
            foreach (var need in orders.GetUpcomingVisits(Game.CustomersPerDay).SelectMany(visit => visit.Ingredients)
                .Where(item => item.ingredient.Id != "cucumber_slice").GroupBy(item => item.ingredient))
            {
                Assert.AreEqual(need.Sum(item => item.quantity), Inventory.GetQuantity(need.Key), need.Key.Id);
            }
            Assert.Greater(Owned("cucumber"), 0);

            yield return Tap("LeaveShopButton");
            yield return null;
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.IsNull(GameObject.Find("ShopTitle"));
            Assert.IsTrue(Cooking.Sandwich.HasBread);
        }

        [UnityTest]
        public IEnumerator ShoppingList_StopsAtTheLastAffordableOrder()
        {
            Money.Restore(30000);
            Assert.AreEqual(ShoppingListResult.NotEnoughMoney, shop.AddShoppingList(4));
            Assert.Greater(shop.Cart.ItemCount, 0);
            Assert.LessOrEqual(shop.Cart.Total, 30000);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RestockingDuringTheDay_KeepsTheSandwich()
        {
            shop.Cart.Add(Item("baguette").Ingredient);
            shop.Cart.Add(Item("pork").Ingredient);
            shop.Purchase();
            yield return Tap("LeaveShopButton");
            yield return new WaitForSeconds(0.5f);
            yield return PrepareBread();
            yield return DropOnBread("pork");
            Assert.AreEqual(0, Owned("pork"));
            yield return DropOnBread("pork", 150);
            Assert.AreEqual(1, Placement.Pieces.Count, "An empty ingredient cannot be used");

            yield return Tap("ShopButton");
            yield return null;
            yield return TapPlus("pork");
            yield return Tap("BuyButton");
            yield return new WaitForSeconds(0.3f);
            yield return Tap("ConfirmButton");
            yield return Tap("LeaveShopButton");
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(1, Placement.Pieces.Count);
            yield return DropOnBread("pork", 150);
            Assert.AreEqual(2, Placement.Pieces.Count);
        }
    }
}
