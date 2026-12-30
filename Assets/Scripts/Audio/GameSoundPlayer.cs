using System;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Plays the effects. Moments without a clip stay silent.</summary>
    public class GameSoundPlayer : MonoBehaviour
    {
        [SerializeField] private SoundLibrary library;
        [SerializeField] private SoundSettings settings;
        [SerializeField, Tooltip("How many effects can be heard at once.")] private AudioSource[] voices = Array.Empty<AudioSource>();
        [SerializeField] private AudioSource ovenSource;

        private readonly Dictionary<GameSound, float> lastPlayed = new Dictionary<GameSound, float>();
        private int nextVoice;
        private bool ovenRunning;

        public bool IsOvenAudible => ovenSource.isPlaying;

        /// <summary>Raised for every effect that is really played.</summary>
        public event Action<GameSound> Played;

        private void OnEnable()
        {
            settings.Changed += HandleSettingsChanged;
            ButtonSound.Clicked += HandleButtonClicked;
        }

        private void OnDisable()
        {
            settings.Changed -= HandleSettingsChanged;
            ButtonSound.Clicked -= HandleButtonClicked;
        }

        public void Play(GameSound sound, float delay = 0f)
        {
            if (!settings.EffectsOn || voices.Length == 0) return;
            SoundLibrary.Entry entry = library.Find(sound);
            if (entry == null) return;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound, out float last) && now - last < entry.minimumInterval) return;
            lastPlayed[sound] = now;

            AudioSource voice = TakeVoice();
            voice.clip = entry.clip;
            voice.volume = entry.volume;
            voice.pitch = 1f + UnityEngine.Random.Range(-entry.pitchVariation, entry.pitchVariation);
            if (delay > 0f) voice.PlayDelayed(delay);
            else voice.Play();
            Played?.Invoke(sound);
        }

        /// <summary>The oven ticks as long as something bakes in it. Safe to call every frame.</summary>
        public void SetOvenRunning(bool running)
        {
            if (ovenRunning == running) return;
            ovenRunning = running;
            RefreshOven();
        }

        // Prefers a silent voice. When all are busy, the one that started first gives way.
        private AudioSource TakeVoice()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource candidate = voices[(nextVoice + i) % voices.Length];
                if (candidate.isPlaying) continue;
                nextVoice = (nextVoice + i + 1) % voices.Length;
                return candidate;
            }
            AudioSource oldest = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            return oldest;
        }

        private void RefreshOven()
        {
            SoundLibrary.Entry entry = library.Find(GameSound.OvenLoop);
            if (!ovenRunning || !settings.EffectsOn || entry == null)
            {
                ovenSource.Stop();
                return;
            }
            ovenSource.clip = entry.clip;
            ovenSource.volume = entry.volume;
            ovenSource.Play();
        }

        private void HandleSettingsChanged()
        {
            if (!settings.EffectsOn) foreach (AudioSource voice in voices) voice.Stop();
            if (ovenSource.isPlaying != (ovenRunning && settings.EffectsOn)) RefreshOven();
        }

        private void HandleButtonClicked(GameSound sound) => Play(sound);
    }
}
