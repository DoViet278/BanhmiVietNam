using NUnit.Framework;
using UnityEngine;

namespace BanhMi.Tests
{
    public class SpreadMaskTests
    {
        private static SpreadMask Create() => new SpreadMask(200, 60, point => point.x > 0.1f && point.x < 0.9f);

        [Test]
        public void Stroke_CoversGradually_AndNeverOutsideTheBread()
        {
            SpreadMask mask = Create();
            Assert.AreEqual(0f, mask.Coverage);
            mask.Stroke(new Vector2(0, 30), new Vector2(100, 30), 12);
            float first = mask.Coverage;
            mask.Stroke(new Vector2(100, 30), new Vector2(200, 30), 12);

            Assert.Greater(first, 0.1f);
            Assert.Greater(mask.Coverage, first);
            for (int y = 0; y < 60; y++)
            {
                Assert.AreEqual(0f, mask.GetAmount(10, y));
                Assert.AreEqual(0f, mask.GetAmount(190, y));
            }
        }

        [Test]
        public void Consistency_IsHigherForAnEvenSpreadThanForALump()
        {
            SpreadMask even = Create();
            for (int y = 0; y <= 60; y += 10) even.Stroke(new Vector2(0, y), new Vector2(200, y), 12);
            SpreadMask lumpy = Create();
            lumpy.Stroke(new Vector2(20, 30), new Vector2(180, 30), 12);
            for (int i = 0; i < 6; i++) lumpy.Stroke(new Vector2(60, 30), new Vector2(75, 30), 12);

            Assert.Greater(even.Coverage, 0.95f);
            Assert.Greater(even.GetConsistency(), lumpy.GetConsistency());
        }

        [Test]
        public void Scale_ZeroClearsEverything()
        {
            SpreadMask mask = Create();
            mask.Stroke(new Vector2(40, 30), new Vector2(150, 30), 12);
            mask.Scale(0f);
            Assert.AreEqual(0f, mask.Coverage);
            Assert.AreEqual(0f, mask.GetConsistency());
        }

        [Test]
        public void Distribution_TellsOneSideFromTheWholeBread()
        {
            var even = new SpreadMask(320, 100, point => true);
            var oneSided = new SpreadMask(320, 100, point => true);
            foreach (float y in new[] { 20f, 50f, 80f })
            {
                even.Stroke(new Vector2(15, y), new Vector2(305, y), 18f);
                oneSided.Stroke(new Vector2(15, y), new Vector2(145, y), 18f);
            }
            Assert.Greater(even.GetDistribution(), 0.85f);
            Assert.Less(oneSided.GetDistribution(), 0.4f);
            Assert.Greater(oneSided.GetConsistency(), 0.6f, "Thickness alone does not notice it");
            Assert.AreEqual(1f, even.GetThickness(), 0.2f);
            even.Scale(0f);
            Assert.AreEqual(0f, even.GetDistribution());
            Assert.AreEqual(0f, even.GetThickness());
        }
    }
}
