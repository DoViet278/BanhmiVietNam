using NUnit.Framework;
using UnityEngine;

namespace BanhMi.Tests
{
    public class ToastSettingsTests
    {
        [Test]
        public void State_FollowsHeatingTime()
        {
            var settings = ScriptableObject.CreateInstance<ToastSettings>();
            Assert.AreEqual(BreadState.Raw, settings.GetState(0f, false));
            Assert.AreEqual(BreadState.Toasting, settings.GetState(settings.ToastedAfter - 0.1f, true));
            Assert.AreEqual(BreadState.Raw, settings.GetState(settings.ToastedAfter - 0.1f, false));
            Assert.AreEqual(BreadState.Toasted, settings.GetState(settings.ToastedAfter, true));
            Assert.AreEqual(BreadState.Burnt, settings.GetState(settings.BurntAfter, false));
            Assert.AreNotEqual(settings.GetCrustColor(0f), settings.GetCrustColor(settings.ToastedAfter));
            Assert.AreNotEqual(settings.GetCrustColor(settings.ToastedAfter), settings.GetCrustColor(settings.BurntAfter));
            Object.DestroyImmediate(settings);
        }
    }
}
