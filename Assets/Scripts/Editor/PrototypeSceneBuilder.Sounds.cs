using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi.EditorTools
{
    /// <summary>Sound players, their connections and the switches in the settings.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private const int EffectVoices = 8;

        private static readonly string[] OpeningButtons =
        {
            "ShopButton", "SettingsButton", "CustomerBookButton", "ReportCustomerBookButton", "RecipeBookButton", "ShopRecipeBookButton",
            "ReputationButton", "MissionsButton", "ShopMissionsButton", "ReportMissionsButton", "EventButton", "ReportUpgradesButton", "UpgradesButton"
        };

        private static readonly string[] ClosingButtons =
        {
            "CloseButton", "CancelButton", "CustomerBookBackButton", "BookBackButton", "CloseEventsButton", "CloseMissionsButton",
            "CloseReputationButton", "CloseUpgradesButton"
        };

        private static GameSoundPlayer AddSoundSystems(GameObject systems)
        {
            SoundLibrary library = PrototypeSoundBuilder.Build();
            var settings = AddSystem<SoundSettings>(systems);
            var player = AddSystem<GameSoundPlayer>(systems);
            Wiring.Set(player, ("library", library), ("settings", settings), ("ovenSource", AddSource(player, true)));
            Wiring.SetList(player, "voices", Enumerable.Range(0, EffectVoices).Select(_ => (Object)AddSource(player, false)));

            var music = AddSystem<MusicPlayer>(systems);
            Wiring.Set(music, ("library", library), ("settings", settings), ("game", systems.GetComponentInChildren<GameManager>()),
                ("events", systems.GetComponentInChildren<DailyEventManager>()), ("first", AddSource(music, true)),
                ("second", AddSource(music, true)), ("ambience", AddSource(music, true)));

            Wiring.Set(AddSystem<GameSoundTriggers>(systems), ("sounds", player), ("game", systems.GetComponentInChildren<GameManager>()),
                ("orders", systems.GetComponentInChildren<OrderManager>()), ("shop", systems.GetComponentInChildren<IngredientShopManager>()));
            return player;
        }

        private static AudioSource AddSource(Component owner, bool loops)
        {
            var source = owner.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loops;
            source.spatialBlend = 0f;
            // Music must not be the one to go when many effects sound together.
            source.priority = loops ? 0 : 128;
            if (loops) source.volume = 0f;
            return source;
        }

        /// <summary>Runs last, when every window exists.</summary>
        private static void ConnectSounds(RectTransform canvas, GameObject systems, GameSoundPlayer player)
        {
            foreach (ToastUI toast in canvas.GetComponentsInChildren<ToastUI>(true)) Wiring.Set(toast, "sounds", player);
            foreach (NoticeBannerUI banner in canvas.GetComponentsInChildren<NoticeBannerUI>(true)) Wiring.Set(banner, "sounds", player);
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                ButtonSound sound = AddButtonSound(button);
                if (OpeningButtons.Contains(button.name)) Wiring.Set(sound, "sound", (int)GameSound.WindowOpen);
                else if (ClosingButtons.Contains(button.name)) Wiring.Set(sound, "sound", (int)GameSound.WindowClose);
            }

            Transform window = canvas.Find("Settings/Popup/Window");
            Button music = SoundSwitch("MusicButton", window, -176);
            Button effects = SoundSwitch("EffectsButton", window, 176);
            Wiring.Set(window.gameObject.AddComponent<SoundSettingsUI>(), ("settings", systems.GetComponentInChildren<SoundSettings>()),
                ("musicButton", music), ("musicText", music.GetComponentInChildren<TMP_Text>()),
                ("effectsButton", effects), ("effectsText", effects.GetComponentInChildren<TMP_Text>()));
        }

        private static ButtonSound AddButtonSound(Button button)
        {
            var sound = button.GetComponent<ButtonSound>();
            return sound != null ? sound : button.gameObject.AddComponent<ButtonSound>();
        }

        private static Button SoundSwitch(string name, Transform window, float x)
        {
            Button button = LabelledButton(name, window, Green, "Âm thanh: Bật", null);
            Place((RectTransform)button.transform, new Vector2(0.5f, 1), new Vector2(x, -272), new Vector2(328, 116));
            AutoSize(button.GetComponentInChildren<TMP_Text>(), 26, 38);
            return button;
        }
    }
}
