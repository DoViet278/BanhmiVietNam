using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class CuttingTests : GameplayTestBase
    {
        private CucumberCuttingController cutting;
        private SliceBowl bowl;

        private IngredientData Slice => Ingredient("cucumber").PreparedForm;

        private IEnumerator PutCucumberOnBoard(PointerKind kind = PointerKind.Touch)
        {
            UsePointer(kind);
            cutting = Object.FindFirstObjectByType<CucumberCuttingController>();
            bowl = Object.FindFirstObjectByType<SliceBowl>();
            yield return Pointer.Drag(Center(Button("cucumber")), Center(GameObject.Find("CuttingStation")));
            yield return new WaitForSeconds(0.3f);
        }

        private Vector2 OnCucumber(float x, float y) => ToScreen(cutting.View.Rect.TransformPoint(new Vector3(x, y)));

        /// <summary>One straight swipe that leaves a slice of the given thickness.</summary>
        private IEnumerator Swipe(float thickness)
        {
            float x = cutting.CutEnd - thickness;
            yield return Pointer.Drag(OnCucumber(x, 110), OnCucumber(x, -110));
        }

        [UnityTest]
        public IEnumerator Cucumber_IsPlacedAndSlicedBySwiping([Values] PointerKind kind)
        {
            yield return PutCucumberOnBoard(kind);
            Assert.IsTrue(cutting.HasCucumber);
            Assert.AreEqual(TestStock - 1, Inventory.GetQuantity(Ingredient("cucumber")));

            float before = cutting.CutEnd;
            yield return Swipe(40);
            yield return Swipe(60);

            Assert.AreEqual(2, bowl.Slices.Count);
            Assert.AreEqual(2, Inventory.GetQuantity(Slice));
            Assert.AreEqual(40f, bowl.Slices[0].Thickness, 3f);
            Assert.AreEqual(60f, bowl.Slices[1].Thickness, 3f);
            Assert.AreEqual(before - 100f, cutting.CutEnd, 3f);
        }

        [UnityTest]
        public IEnumerator Knife_FromItsRest_CutsSeveralSlicesWithoutLifting()
        {
            yield return PutCucumberOnBoard();
            float end = cutting.CutEnd;
            yield return Pointer.Press(Center(GameObject.Find("ChefKnifeRest")));
            yield return Pointer.MoveTo(OnCucumber(end - 40, 110));
            yield return Pointer.MoveTo(OnCucumber(end - 40, -110));
            yield return Pointer.MoveTo(OnCucumber(end - 80, -110));
            yield return Pointer.MoveTo(OnCucumber(end - 80, 110));
            yield return Pointer.Release();
            Assert.AreEqual(2, bowl.Slices.Count);
        }

        [UnityTest]
        public IEnumerator InvalidSwipes_CutNothing()
        {
            yield return PutCucumberOnBoard();
            float end = cutting.CutEnd;
            yield return Swipe(200);
            yield return Swipe(5);
            yield return Pointer.Drag(OnCucumber(end - 200, 110), OnCucumber(end + 60, -110));
            yield return Pointer.Drag(OnCucumber(end - 40, 110), OnCucumber(end - 40, 0), OnCucumber(end - 40, 110));
            Assert.AreEqual(0, bowl.Slices.Count);
            Assert.AreEqual(end, cutting.CutEnd);
        }

        [UnityTest]
        public IEnumerator Slices_AreDraggedFromTheBowlIntoTheSandwich_AndReturned()
        {
            yield return PrepareBread();
            yield return PutCucumberOnBoard();
            yield return Swipe(40);
            yield return Swipe(70);
            yield return new WaitForSeconds(0.7f);

            yield return Pointer.Drag(Center(bowl), OnBread(-100, 0));
            Assert.AreEqual(1, Cooking.Sandwich.GetCount(Slice));
            Assert.AreEqual(1, bowl.Slices.Count);
            Assert.AreEqual(1, Placement.Pieces.Count);
            Assert.AreEqual(1, bowl.UsedThicknesses.Count);
            Assert.AreEqual(1f, GameObject.Find("SandwichStation").GetComponent<CanvasGroup>().alpha);

            yield return Tap("ResetSandwichButton");
            Assert.AreEqual(2, bowl.Slices.Count);
            Assert.AreEqual(0, bowl.UsedThicknesses.Count);
        }

        [UnityTest]
        public IEnumerator EmptyBowl_GivesAHint()
        {
            yield return PrepareBread();
            yield return Pointer.Drag(Center(GameObject.Find("SliceBowl")), OnBread(0, 0));
            Assert.AreEqual(0, Cooking.Sandwich.FillingCount);
            StringAssert.Contains("Cắt dưa leo", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator WholeCucumber_CanBeUsedUp_ThenReplaced()
        {
            yield return PutCucumberOnBoard();
            for (int i = 0; i < 12 && cutting.HasCucumber; i++) yield return Swipe(60);
            Assert.IsFalse(cutting.HasCucumber);
            Assert.GreaterOrEqual(bowl.Slices.Count, 8);

            yield return PutCucumberOnBoard();
            Assert.IsTrue(cutting.HasCucumber);
        }

        [UnityTest]
        public IEnumerator StationButton_SwitchesBothWays_AndRestartClearsTheBoard()
        {
            yield return PutCucumberOnBoard();
            yield return Swipe(40);
            yield return Tap("StationButton");
            Assert.AreEqual(1f, GameObject.Find("SandwichStation").GetComponent<CanvasGroup>().alpha);
            yield return Tap("StationButton");
            Assert.AreEqual(1f, GameObject.Find("CuttingStation").GetComponent<CanvasGroup>().alpha);

            Object.FindFirstObjectByType<GameManager>().StartNewGame();
            yield return null;
            Assert.IsFalse(cutting.HasCucumber);
            Assert.AreEqual(0, bowl.Slices.Count);
            Assert.AreEqual(0, Inventory.GetQuantity(Slice));
        }
    }
}
