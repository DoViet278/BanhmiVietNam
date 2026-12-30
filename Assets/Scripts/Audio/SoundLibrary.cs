using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Which clip belongs to which moment, and how loud it is.</summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Banh Mi/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public GameSound sound;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0f, 0.3f), Tooltip("Random pitch change, so that frequent sounds do not become tiring.")]
            public float pitchVariation;
            [Min(0f), Tooltip("Seconds before the same sound may start again.")]
            public float minimumInterval;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        [Header("Music")]
        [SerializeField] private AudioClip kitchenMusic;
        [SerializeField, Tooltip("In the market and while looking at the daily report.")] private AudioClip marketMusic;
        [SerializeField, Tooltip("In the kitchen on a day with an event.")] private AudioClip eventMusic;
        [SerializeField] private AudioClip streetAmbience;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.35f;
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.8f;

        public AudioClip KitchenMusic => kitchenMusic;
        public AudioClip MarketMusic => marketMusic;
        public AudioClip EventMusic => eventMusic != null ? eventMusic : kitchenMusic;
        public AudioClip StreetAmbience => streetAmbience;
        public float MusicVolume => musicVolume;
        public float AmbienceVolume => ambienceVolume;
        public float FadeDuration => fadeDuration;

        /// <summary>Null when the moment has no clip. It is silent then.</summary>
        public Entry Find(GameSound sound)
        {
            foreach (Entry entry in entries) if (entry.sound == sound && entry.clip != null) return entry;
            return null;
        }
    }
}
