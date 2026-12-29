using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>Money and cart rules, checked with the real prices.</summary>
    public class ShoppingCartTests
    {
        private IngredientCatalog catalog;
        private GameObject host;
        private MoneyManager money;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<IngredientCatalog>(
                "Assets/ScriptableObjects/Ingredients/IngredientCatalog.asset");
            host = new GameObject("Money test");
            money = host.AddComponent<MoneyManager>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        private IngredientData Get(string id) => catalog.Ingredients.First(item => item.Id == id);

        [Test]
        public void Cart_SumsPricesAndRemovesEmptyLines()
        {
            var cart = new ShoppingCart();
            cart.Add(Get("baguette"), 2);
            cart.Add(Get("pork"), 3);
            Assert.AreEqual(2 * Get("baguette").PurchasePrice + 3 * Get("pork").PurchasePrice, cart.Total);
            Assert.AreEqual(5, cart.ItemCount);

            cart.Add(Get("pork"), -3);
            Assert.AreEqual(1, cart.Items.Count);
            cart.Clear();
            Assert.IsTrue(cart.IsEmpty);
            Assert.AreEqual(0, cart.Total);
        }

        [Test]
        public void Cart_StaysWithinLimits()
        {
            var cart = new ShoppingCart();
            cart.Add(Get("chili"), -1);
            Assert.AreEqual(0, cart.GetQuantity(Get("chili")));
            cart.Add(Get("chili"), 1000);
            Assert.AreEqual(ShoppingCart.MaxQuantity, cart.GetQuantity(Get("chili")));
        }

        [Test]
        public void Spending_NeverGoesBelowZero()
        {
            money.Restore(5000);
            Assert.IsFalse(money.TrySpend(5001));
            Assert.IsFalse(money.TrySpend(-1));
            Assert.AreEqual(5000, money.Balance);
            Assert.IsTrue(money.TrySpend(5000));
            Assert.AreEqual(0, money.Balance);
        }
    }
}
