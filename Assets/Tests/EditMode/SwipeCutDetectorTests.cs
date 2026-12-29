using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BanhMi.Tests
{
    public class SwipeCutDetectorTests
    {
        private static List<Vector2> Run(params Vector2[] path)
        {
            var cuts = new List<Vector2>();
            var detector = new SwipeCutDetector(50f);
            detector.Crossed += (x, slant) => cuts.Add(new Vector2(x, slant));
            detector.Begin(path[0]);
            for (int i = 1; i < path.Length; i++) detector.MoveTo(path[i]);
            return cuts;
        }

        [Test]
        public void CrossingInOneFastJump_IsOneCut()
        {
            List<Vector2> cuts = Run(new Vector2(20, 100), new Vector2(20, -100));
            Assert.AreEqual(1, cuts.Count);
            Assert.AreEqual(20f, cuts[0].x, 0.01f);
            Assert.AreEqual(0f, cuts[0].y, 0.01f);
        }

        [Test]
        public void SlowStroke_MeasuresPositionAndSlantAtTheEdges()
        {
            List<Vector2> cuts = Run(new Vector2(0, 100), new Vector2(50, 0), new Vector2(100, -100));
            Assert.AreEqual(1, cuts.Count);
            Assert.AreEqual(50f, cuts[0].x, 0.01f);
            Assert.AreEqual(50f, cuts[0].y, 0.01f);
        }

        [Test]
        public void SawingBackAndForth_CutsEachTime()
        {
            Assert.AreEqual(3, Run(new Vector2(0, 80), new Vector2(0, -80), new Vector2(-30, 80), new Vector2(-60, -80)).Count);
        }

        [Test]
        public void TurningBackOrStartingInside_IsNoCut()
        {
            Assert.AreEqual(0, Run(new Vector2(0, 80), new Vector2(0, -20), new Vector2(0, 80)).Count);
            Assert.AreEqual(0, Run(new Vector2(0, 0), new Vector2(0, -80)).Count);
            Assert.AreEqual(0, Run(new Vector2(0, 80), new Vector2(200, 90)).Count);
        }
    }
}
