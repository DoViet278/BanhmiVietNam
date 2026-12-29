using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class ToastingTests : GameplayTestBase
    {
        [UnityTest]
        public IEnumerator Bread_IsToastedInTheOven_AndReturnsOpen([Values] PointerKind kind)
        {
            UsePointer(kind);
            Assert.AreEqual(BreadState.Raw, Toasting.State);
            Assert.IsFalse(Toasting.IsReadyForFillings);

            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            Assert.AreEqual(BreadState.Toasting, Toasting.State);
            Assert.IsNotNull(GameObject.Find("HeatingBar"));

            yield return new WaitForSeconds(4.2f);
            Assert.AreEqual(BreadState.Toasted, Toasting.State);

            yield return Pointer.Drag(Center(GameObject.Find("Oven")), Center(GameObject.Find("SandwichStation")));
            float heated = Toasting.HeatedSeconds;
            Assert.IsTrue(Toasting.IsReadyForFillings);
            Assert.IsNotNull(GameObject.Find("OpenPart"));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(heated, Toasting.HeatedSeconds, "Heating must stop outside the oven");
        }

        [UnityTest]
        public IEnumerator Bread_BurnsWhenLeftTooLong()
        {
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return new WaitForSeconds(8.3f);
            Assert.AreEqual(BreadState.Burnt, Toasting.State);
        }

        [UnityTest]
        public IEnumerator RawBread_DoesNotTakeFillings()
        {
            yield return DropOnBread("pork");
            Assert.AreEqual(0, Cooking.Sandwich.FillingCount);
            StringAssert.Contains("Nướng", TextOf("Toast/Message"));
        }

        [UnityTest]
        public IEnumerator Bread_DroppedElsewhere_ReturnsToBoard()
        {
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("OrderLine")));
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Toasting.IsInOven);
            Assert.IsNotNull(GameObject.Find("BreadWhole"));
        }

        [UnityTest]
        public IEnumerator Bread_RemovedWhileInOven_CanBeReplacedStraightIntoTheOven()
        {
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return Tap("Item_baguette");
            Assert.IsFalse(Toasting.IsInOven);
            Assert.IsFalse(Cooking.Sandwich.HasBread);

            yield return Pointer.Drag(Center(Button("baguette")), Center(GameObject.Find("Oven")));
            Assert.IsTrue(Toasting.IsInOven);
            Assert.Less(Toasting.HeatedSeconds, 0.5f);
        }

        [UnityTest]
        public IEnumerator CompletingWhileBreadIsInTheOven_IsRefused()
        {
            yield return PrepareBread();
            yield return Pointer.Drag(OnBread(0, 0), Center(GameObject.Find("Oven")));
            yield return Tap("CompleteOrderButton");
            Assert.IsFalse(Cooking.IsLocked);
        }
    }
}
