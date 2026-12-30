using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Whether the player wants music and effects. Kept with the device and not in the saved game,
    /// so starting over does not turn the music back on.
    /// </summary>
    public class SoundSettings : MonoBehaviour
    {
        /// <summary>Tests use their own prefix, so they never touch the player's choice.</summary>
        public static string KeyPrefix { get; set; } = "sound.";

        private static string MusicKey => KeyPrefix + "music";
        private static string EffectsKey => KeyPrefix + "effects";

        public bool MusicOn => PlayerPrefs.GetInt(MusicKey, 1) != 0;
        public bool EffectsOn { get; private set; } = true;

        public event Action Changed;

        // Read once: this one is asked for every single sound.
        private void Awake() => EffectsOn = PlayerPrefs.GetInt(EffectsKey, 1) != 0;

        public void SetMusic(bool on) => Store(MusicKey, on);

        public void SetEffects(bool on)
        {
            EffectsOn = on;
            Store(EffectsKey, on);
        }

        private void Store(string key, bool on)
        {
            PlayerPrefs.SetInt(key, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
