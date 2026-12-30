using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BanhMi.Tests
{
    /// <summary>Which sound is played when, in the real scene. How it sounds is for people to judge.</summary>
    public class SoundTests : GameplayTestBase
    {
        private GameSoundPlayer player;
        private MusicPlayer music;
        private SoundSettings settings;
        private readonly List<GameSound> heard = new List<GameSound>();

        protected override IEnumerator StartState()
        {
            FindPlayers();
            yield return base.StartState();
        }

        private void FindPlayers()
        {
            player = Object.FindFirstObjectByType<GameSoundPlayer>();
            music = Object.FindFirstObjectByType<MusicPlayer>();
            settings = Object.FindFirstObjectByType<SoundSettings>();
            heard.Clear();
            player.Played += heard.Add;
        }

        private static void Click(string name) => Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(button => button.name == name).onClick.Invoke();

        [UnityTest]
        public IEnumerator OpeningTheStall_PlaysOneMelodyAndTheKitchenMusic()
        {
            Assert.AreEqual(1, heard.Count(sound => sound == GameSound.DayOpen));
            CollectionAssert.DoesNotContain(heard, GameSound.CustomerArrive);
            Assert.AreEqual("music_kitchen", music.Track.name);
            Assert.IsTrue(music.IsAudible, "music");
            Assert.IsTrue(music.IsStreetAudible, "street");
            yield break;
        }

        [UnityTest]
        public IEnumerator EndOfTheDay_ChangesTheMusicAndSilencesTheStreet()
        {
            Game.CloseEarly();
            CollectionAssert.Contains(heard, GameSound.DayEnd);
            Assert.AreEqual("music_shop", music.Track.name);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(music.IsStreetAudible);
            Assert.IsTrue(music.IsAudible);
            int playing = music.GetComponents<AudioSource>().Count(source => source.isPlaying);
            Assert.AreEqual(1, playing, "the old piece must have stopped");
        }

        [UnityTest]
        public IEnumerator DayWithAnEvent_PlaysTheFestivalMusic()
        {
            var events = Object.FindFirstObjectByType<DailyEventManager>();
            DailyEventData data = events.Config.Find("busy_street");
            int day = Mathf.Max(Progress.CurrentDay + 1, data.MinimumDay);
            Progress.Restore(day - 1, Progress.CustomersServed);
            Assert.IsTrue(events.Schedule(data, day));
            Game.CloseEarly();
            Game.StartNextDay();
            Assert.AreEqual("music_shop", music.Track.name);
            Game.OpenForBusiness();
            Assert.AreEqual("music_festival", music.Track.name);
            yield break;
        }

        [UnityTest]
        public IEnumerator Oven_TicksOnlyWhileBreadBakes()
        {
            Assert.IsFalse(player.IsOvenAudible);
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return null;
            CollectionAssert.Contains(heard, GameSound.PickUp);
            CollectionAssert.Contains(heard, GameSound.OvenStart);
            Assert.IsTrue(player.IsOvenAudible);

            // A window stops the clock of the kitchen, and with it the oven.
            Click("SettingsButton");
            yield return null;
            yield return null;
            Assert.IsFalse(player.IsOvenAudible, "paused");
            Click("CloseButton");
            yield return null;
            yield return null;
            Assert.IsTrue(player.IsOvenAudible, "continued");

            yield return Pointer.Drag(Center(GameObject.Find("Oven")), Center(GameObject.Find("CuttingBoard")));
            yield return null;
            Assert.IsFalse(player.IsOvenAudible, "taken out");
            CollectionAssert.Contains(heard, GameSound.Place);
        }

        [UnityTest]
        public IEnumerator Windows_AreHeard()
        {
            Click("SettingsButton");
            CollectionAssert.AreEqual(new[] { GameSound.WindowOpen }, heard.Where(IsInterface).ToArray());
            heard.Clear();
            Click("CloseButton");
            CollectionAssert.AreEqual(new[] { GameSound.WindowClose }, heard.Where(IsInterface).ToArray());
            yield break;
        }

        private static bool IsInterface(GameSound sound) =>
            sound == GameSound.ButtonTap || sound == GameSound.WindowOpen || sound == GameSound.WindowClose;

        [UnityTest]
        public IEnumerator Switches_SilenceTheGameAndAreRemembered()
        {
            Click("SettingsButton");
            Click("MusicButton");
            Click("EffectsButton");
            Assert.AreEqual("Nhạc nền: Tắt", TextIn("MusicButton"));
            Assert.AreEqual("Âm thanh: Tắt", TextIn("EffectsButton"));
            heard.Clear();
            player.Play(GameSound.Coins);
            Assert.IsEmpty(heard);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(music.IsAudible);
            Assert.IsFalse(music.IsStreetAudible);

            yield return LoadGame();
            FindPlayers();
            yield return null;
            Assert.IsFalse(settings.MusicOn);
            Assert.IsFalse(settings.EffectsOn);
            Assert.IsFalse(music.IsAudible);

            Click("SettingsButton");
            Click("MusicButton");
            Click("EffectsButton");
            yield return null;
            Assert.IsTrue(music.IsAudible);
            player.Play(GameSound.Coins);
            CollectionAssert.Contains(heard, GameSound.Coins);
        }

        private static string TextIn(string name) => GameObject.Find(name).GetComponentInChildren<TMPro.TMP_Text>().text;

        [UnityTest]
        public IEnumerator WarningsAndPurchases_AreHeard()
        {
            Object.FindFirstObjectByType<ToastUI>().ShowWarning("…");
            CollectionAssert.Contains(heard, GameSound.Error);

            var shop = Object.FindFirstObjectByType<IngredientShopManager>();
            Money.Restore(1000000);
            shop.Cart.Add(Ingredient("baguette"));
            Assert.AreEqual(PurchaseResult.Success, shop.Purchase());
            CollectionAssert.Contains(heard, GameSound.Purchase);
            yield break;
        }

        [UnityTest]
        public IEnumerator ServedOrder_IsHeardUntilTheNextCustomer()
        {
            Cooking.AddIngredient(Ingredient("chili"));
            Cooking.CompleteOrder();
            yield return new WaitUntil(() => Game.IsShowingResult);
            CollectionAssert.IsSubsetOf(new[] { GameSound.Coins }, heard);
            Assert.AreEqual(1, heard.Count(sound => sound >= GameSound.ScoreExcellent && sound <= GameSound.ScorePoor));
            Click("ContinueButton");
            yield return new WaitUntil(() => !Game.IsServing);
            CollectionAssert.Contains(heard, GameSound.CustomerArrive);
        }

        [Test]
        public void EveryMoment_HasAClip_AndEveryButtonASound()
        {
            var library = Resources.FindObjectsOfTypeAll<SoundLibrary>().Single();
            foreach (GameSound sound in System.Enum.GetValues(typeof(GameSound))) Assert.IsNotNull(library.Find(sound), sound.ToString());
            Assert.IsNotNull(library.MarketMusic);
            Assert.IsNotNull(library.StreetAmbience);
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsNotNull(button.GetComponent<ButtonSound>(), button.name);
            }
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }
    }
}
