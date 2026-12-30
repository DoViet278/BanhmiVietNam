using System.Collections;
using System.Linq;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Chooses the music for the part of the day and fades from one piece to the next.</summary>
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private SoundLibrary library;
        [SerializeField] private SoundSettings settings;
        [SerializeField] private GameManager game;
        [SerializeField] private DailyEventManager events;
        [SerializeField] private AudioSource first;
        [SerializeField] private AudioSource second;
        [SerializeField] private AudioSource ambience;

        private AudioSource current;
        private AudioSource previous;
        private Coroutine routine;

        /// <summary>The chosen piece, also while the music is turned off.</summary>
        public AudioClip Track => current != null ? current.clip : null;
        public bool IsAudible => current != null && current.isPlaying;
        public bool IsStreetAudible => ambience.isPlaying;

        private void OnEnable()
        {
            game.PhaseChanged += HandlePhaseChanged;
            settings.Changed += Refresh;
        }

        private void OnDisable()
        {
            game.PhaseChanged -= HandlePhaseChanged;
            settings.Changed -= Refresh;
        }

        // The title screen appears before any phase begins.
        private void Start() => Refresh();

        private void HandlePhaseChanged(GamePhase phase) => Refresh();

        private void Refresh()
        {
            AudioClip track = ChooseTrack();
            if (current == null || current.clip != track)
            {
                previous = current != null ? current : second;
                current = previous == first ? second : first;
                current.Stop();
                current.clip = track;
                current.volume = 0f;
            }
            ambience.clip = library.StreetAmbience;
            if (settings.MusicOn)
            {
                Begin(current);
                if (IsServingToday) Begin(ambience);
            }
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(FadeRoutine());
        }

        private bool IsServingToday => game.Phase == GamePhase.Open;

        private AudioClip ChooseTrack()
        {
            if (!IsServingToday) return library.MarketMusic;
            return events.ActiveEvents.Any() ? library.EventMusic : library.KitchenMusic;
        }

        private static void Begin(AudioSource source)
        {
            if (source.clip != null && !source.isPlaying) source.Play();
        }

        // Runs only while something changes, so the music costs nothing per frame afterwards.
        private IEnumerator FadeRoutine()
        {
            float music = settings.MusicOn ? library.MusicVolume : 0f;
            float street = settings.MusicOn && IsServingToday ? library.AmbienceVolume : 0f;
            bool changing = true;
            while (changing)
            {
                yield return null;
                float step = Time.unscaledDeltaTime / library.FadeDuration;
                changing = Fade(current, music, step * library.MusicVolume);
                changing |= Fade(previous, 0f, step * library.MusicVolume);
                changing |= Fade(ambience, street, step * library.AmbienceVolume);
            }
            routine = null;
        }

        private static bool Fade(AudioSource source, float target, float step)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (!Mathf.Approximately(source.volume, target)) return true;
            if (target <= 0f) source.Stop();
            return false;
        }
    }
}
