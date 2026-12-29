using System;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Sound hooks. Assign clips in the Inspector; events without a clip stay silent.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class CookingSoundPlayer : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public CookingSound sound;
            public AudioClip clip;
        }

        [SerializeField] private AudioSource source;
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public void Play(CookingSound sound)
        {
            foreach (Entry entry in entries)
            {
                if (entry.sound != sound || entry.clip == null) continue;
                source.PlayOneShot(entry.clip);
                return;
            }
        }
    }
}
