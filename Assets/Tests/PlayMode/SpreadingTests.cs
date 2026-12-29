using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class SpreadingTests : GameplayTestBase
    {
        private SpreadingController spreading;

        private IEnumerator Prepare(PointerKind kind = PointerKind.Touch)
        {
            UsePointer(kind);
            spreading = Object.FindFirstObjectByType<SpreadingController>();
            yield return PrepareBread();
        }

        private SpreadLayer Layer(string id) => spreading.GetLayer(Ingredient(id));

        private Vector2 KnifeRest => Center(GameObject.Find("KnifeRest"));

        [UnityTest]
        public IEnumerator Knife_DippedInButter_SpreadsAlongItsPath([Values] PointerKind kind)
        {
            yield return Prepare(kind);
            IngredientData butter = Ingredient("butter");
            yield return Pointer.Drag(KnifeRest, Center(Button("butter")), OnBread(-300, 0), OnBread(300, 0));

            Assert.AreEqual(1, Cooking.Sandwich.GetCount(butter));
            Assert.AreEqual(TestStock - 1, Inventory.GetQuantity(butter));
            Assert.Greater(Layer("butter").Coverage, 0.15f);
            Assert.AreEqual(0f, Layer("pate").Coverage, "Each spread has its own layer");
        }

        [UnityTest]
        public IEnumerator Load_StaysOnTheKnifeBetweenStrokes()
        {
            yield return Prepare();
            yield return Pointer.Drag(KnifeRest, Center(Button("pate")), KnifeRest);
            Assert.AreEqual(0, Cooking.Sandwich.FillingCount, "Nothing is used before it touches the bread");

            yield return Pointer.Drag(KnifeRest, OnBread(-250, 40), OnBread(200, 40));
            float first = Layer("pate").Coverage;
            yield return Pointer.Drag(KnifeRest, OnBread(-250, -40), OnBread(200, -40));

            Assert.Greater(Layer("pate").Coverage, first + 0.05f);
            Assert.AreEqual(1, Cooking.Sandwich.GetCount(Ingredient("pate")), "Same load, same portion");
        }

        [UnityTest]
        public IEnumerator Knife_RunsOut_AndCanBeDippedAgain()
        {
            yield return Prepare();
            yield return Pointer.Press(KnifeRest);
            yield return Pointer.MoveTo(Center(Button("butter")));
            yield return Pointer.MoveTo(OnBread(-300, 60));
            for (int i = 0; i < 4; i++)
            {
                float y = 60 - i * 40;
                yield return Pointer.MoveTo(OnBread(i % 2 == 0 ? 300 : -300, y));
            }
            Assert.IsNull(spreading.LoadedIngredient, "2200 units are used up by the fourth pass");

            yield return Pointer.MoveTo(Center(Button("butter")));
            yield return Pointer.MoveTo(OnBread(300, -90));
            yield return Pointer.MoveTo(OnBread(-300, -90));
            yield return Pointer.Release();
            Assert.AreEqual(2, Cooking.Sandwich.GetCount(Ingredient("butter")));
            Assert.Greater(Layer("butter").Coverage, 0.6f);
        }

        [UnityTest]
        public IEnumerator CleanKnife_SpreadsNothing()
        {
            yield return Prepare();
            yield return Pointer.Drag(KnifeRest, OnBread(-300, 0), OnBread(300, 0));
            Assert.AreEqual(0, Cooking.Sandwich.FillingCount);
            StringAssert.Contains("Chấm dao", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator DraggingFromTheButton_WorksForKnifeSpreadsAndMayonnaise()
        {
            yield return Prepare();
            yield return Pointer.Drag(Center(Button("pate")), OnBread(-200, 0), OnBread(200, 0));
            yield return Pointer.Drag(Center(Button("mayonnaise")), OnBread(-200, 30), OnBread(0, -30), OnBread(200, 30));
            Assert.Greater(Layer("pate").Coverage, 0.1f);
            Assert.Greater(Layer("mayonnaise").Coverage, 0.02f);
            Assert.IsNull(spreading.LoadedIngredient, "The bottle leaves nothing on the knife");
        }

        [UnityTest]
        public IEnumerator RemovingOrResetting_ClearsTheSpread()
        {
            yield return Prepare();
            yield return Pointer.Drag(Center(Button("butter")), OnBread(-200, 0), OnBread(200, 0));
            yield return Tap("Item_butter");
            Assert.AreEqual(0f, Layer("butter").Coverage);

            yield return Pointer.Drag(Center(Button("butter")), OnBread(-200, 0), OnBread(200, 0));
            Assert.Greater(Layer("butter").Coverage, 0f);
            yield return Tap("ResetSandwichButton");
            Assert.AreEqual(0f, Layer("butter").Coverage);
            Assert.IsNull(spreading.LoadedIngredient);
        }
    }
}
