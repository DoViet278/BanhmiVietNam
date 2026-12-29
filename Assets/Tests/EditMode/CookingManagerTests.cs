using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BanhMi.Tests
{
    /// <summary>Checks the cooking rules against the real ingredient catalog.</summary>
    public class CookingManagerTests
    {
        private const int TestStock = 12;

        private GameObject host;
        private IngredientCatalog catalog;
        private InventoryManager inventory;
        private CookingManager cooking;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<IngredientCatalog>(
                "Assets/ScriptableObjects/Ingredients/IngredientCatalog.asset");
            host = new GameObject("Cooking test");
            inventory = host.AddComponent<InventoryManager>();
            cooking = host.AddComponent<CookingManager>();

            var serialized = new SerializedObject(cooking);
            serialized.FindProperty("catalog").objectReferenceValue = catalog;
            serialized.FindProperty("inventory").objectReferenceValue = inventory;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            inventory.ResetToStartingStock(catalog);
            foreach (IngredientData item in catalog.Ingredients) inventory.Add(item, TestStock);
            cooking.BeginSandwich();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        private IngredientData Get(string id) => catalog.Ingredients.First(item => item.Id == id);

        [Test]
        public void Catalog_HasCompleteUniqueIngredients()
        {
            Assert.AreEqual(13, catalog.Ingredients.Count);
            Assert.AreEqual(13, catalog.Ingredients.Select(item => item.Id).Distinct().Count());
            foreach (IngredientData item in catalog.Ingredients)
            {
                Assert.IsNotEmpty(item.DisplayName);
                Assert.IsNotNull(item.Icon, item.Id);
                Assert.Greater(item.PurchasePrice, 0, item.Id);
                Assert.GreaterOrEqual(item.UnlockLevel, 1, item.Id);
                if (!item.IsBread) Assert.IsNotNull(item.LayerSprite, item.Id);
            }
        }

        [Test]
        public void BeginSandwich_PlacesOneBaguetteFromStock()
        {
            Assert.IsTrue(cooking.Sandwich.HasBread);
            Assert.AreEqual(TestStock - 1, inventory.GetQuantity(Get("baguette")));
        }

        [Test]
        public void Add_SameIngredientRepeatedly_TracksCountAndStock()
        {
            IngredientData pork = Get("pork");
            for (int i = 0; i < 3; i++) Assert.AreEqual(CookingResult.Success, cooking.AddIngredient(pork));

            Assert.AreEqual(3, cooking.Sandwich.GetCount(pork));
            Assert.AreEqual(TestStock - 3, inventory.GetQuantity(pork));
        }

        [Test]
        public void Add_WhenStockIsEmpty_IsRefused()
        {
            IngredientData chili = Get("chili");
            inventory.TryConsume(chili, TestStock);

            Assert.AreEqual(CookingResult.OutOfStock, cooking.AddIngredient(chili));
            Assert.AreEqual(0, cooking.Sandwich.GetCount(chili));
            Assert.AreEqual(0, inventory.GetQuantity(chili));
        }

        [Test]
        public void Add_BeyondPortionLimit_IsRefused()
        {
            IngredientData pate = Get("pate");
            for (int i = 0; i < pate.MaxPortions; i++) cooking.AddIngredient(pate);

            Assert.AreEqual(CookingResult.PortionLimitReached, cooking.AddIngredient(pate));
            Assert.AreEqual(pate.MaxPortions, cooking.Sandwich.GetCount(pate));
        }

        [Test]
        public void Remove_ReturnsPortionToStock()
        {
            IngredientData pork = Get("pork");
            cooking.AddIngredient(pork);
            cooking.AddIngredient(pork);

            Assert.AreEqual(CookingResult.Success, cooking.RemoveIngredient(pork));
            Assert.AreEqual(1, cooking.Sandwich.GetCount(pork));
            Assert.AreEqual(TestStock - 1, inventory.GetQuantity(pork));
        }

        [Test]
        public void Bread_CannotBeRemovedUnderFillings_ButFillingsNeedBread()
        {
            cooking.AddIngredient(Get("pate"));
            Assert.AreEqual(CookingResult.BreadInUse, cooking.RemoveIngredient(Get("baguette")));

            cooking.RemoveIngredient(Get("pate"));
            Assert.AreEqual(CookingResult.Success, cooking.RemoveIngredient(Get("baguette")));
            Assert.AreEqual(CookingResult.BreadRequired, cooking.AddIngredient(Get("pate")));
        }

        [Test]
        public void Reset_ReturnsEverythingAndKeepsABaguette()
        {
            cooking.AddIngredient(Get("pate"));
            cooking.AddIngredient(Get("chili"));

            Assert.AreEqual(CookingResult.Success, cooking.ResetSandwich());
            Assert.AreEqual(0, cooking.Sandwich.FillingCount);
            Assert.IsTrue(cooking.Sandwich.HasBread);
            foreach (IngredientData item in catalog.Ingredients)
            {
                Assert.AreEqual(TestStock - (item.IsBread ? 1 : 0), inventory.GetQuantity(item), item.Id);
            }
        }

        [Test]
        public void Complete_NeedsAFilling_ThenLocksAndSpendsStock()
        {
            IngredientData pork = Get("pork");
            Assert.AreEqual(CookingResult.NoFillings, cooking.CompleteOrder());

            cooking.AddIngredient(pork);
            Assert.AreEqual(CookingResult.Success, cooking.CompleteOrder());
            Assert.AreEqual(CookingResult.Locked, cooking.AddIngredient(pork));
            Assert.AreEqual(CookingResult.Locked, cooking.CompleteOrder());

            cooking.BeginSandwich();
            Assert.AreEqual(0, cooking.Sandwich.FillingCount);
            Assert.AreEqual(TestStock - 1, inventory.GetQuantity(pork));
        }
    }
}
