using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Oven visuals: bread behind the glass, glow, heating bar and smoke.</summary>
    public class OvenView : MonoBehaviour
    {
        [SerializeField] private Image breadImage;
        [SerializeField] private Image glow;
        [SerializeField] private GameObject bar;
        [SerializeField] private RectTransform goldenZone;
        [SerializeField] private RectTransform burntZone;
        [SerializeField] private RectTransform needle;
        [SerializeField] private RectTransform[] smokePuffs;

        private Coroutine smokeRoutine;

        private void Awake()
        {
            StopSmoke();
            SetEmpty();
        }

        /// <summary>Marks the golden and burnt zones on the bar.</summary>
        public void SetZones(float toastedAt, float burntAt)
        {
            SetSpan(goldenZone, toastedAt, burntAt);
            SetSpan(burntZone, burntAt, 1f);
        }

        public void SetEmpty()
        {
            breadImage.enabled = false;
            bar.SetActive(false);
            glow.enabled = false;
        }

        public void SetHeating(float progress, Color breadColor)
        {
            breadImage.enabled = true;
            breadImage.color = breadColor;
            bar.SetActive(true);
            needle.anchorMin = new Vector2(progress, 0f);
            needle.anchorMax = new Vector2(progress, 1f);

            glow.enabled = true;
            Color color = glow.color;
            color.a = 0.45f + 0.15f * Mathf.Sin(Time.time * 6f);
            glow.color = color;
        }

        /// <summary>Hides the bread while the player is carrying it, keeping the bar readable.</summary>
        public void SetBreadTaken()
        {
            breadImage.enabled = false;
            glow.enabled = false;
        }

        public void StartSmoke()
        {
            if (smokeRoutine == null) smokeRoutine = StartCoroutine(SmokeRoutine());
        }

        public void StopSmoke()
        {
            if (smokeRoutine != null) StopCoroutine(smokeRoutine);
            smokeRoutine = null;
            foreach (RectTransform puff in smokePuffs) puff.gameObject.SetActive(false);
        }

        private IEnumerator SmokeRoutine()
        {
            var images = new Graphic[smokePuffs.Length];
            for (int i = 0; i < smokePuffs.Length; i++)
            {
                images[i] = smokePuffs[i].GetComponent<Graphic>();
                smokePuffs[i].gameObject.SetActive(true);
            }

            for (float time = 0f; ; time += Time.deltaTime)
            {
                for (int i = 0; i < smokePuffs.Length; i++)
                {
                    float phase = Mathf.Repeat(time * 0.7f + i / (float)smokePuffs.Length, 1f);
                    smokePuffs[i].anchoredPosition = new Vector2(Mathf.Sin((phase + i) * 5f) * 22f, phase * 130f);
                    smokePuffs[i].localScale = Vector3.one * Mathf.Lerp(0.5f, 1.5f, phase);
                    Color color = images[i].color;
                    color.a = 0.6f * (1f - phase);
                    images[i].color = color;
                }
                yield return null;
            }
        }

        private static void SetSpan(RectTransform rect, float from, float to)
        {
            rect.anchorMin = new Vector2(from, 0f);
            rect.anchorMax = new Vector2(to, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
