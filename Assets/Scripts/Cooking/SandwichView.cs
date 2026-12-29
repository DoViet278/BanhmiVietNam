using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Draws the bread on the board and plays the serving animation.</summary>
    public class SandwichView : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private RectTransform sandwichRoot;
        [SerializeField] private CanvasGroup sandwichGroup;
        [SerializeField] private RectTransform openPart;
        [SerializeField] private GameObject breadFront;
        [SerializeField] private GameObject breadWhole;
        [SerializeField] private RectTransform breadTop;
        [SerializeField] private GameObject emptyHint;

        [Header("Tinted by toasting")]
        [SerializeField] private Graphic[] crustGraphics;
        [SerializeField] private Graphic crumbGraphic;

        /// <summary>Everything that belongs to the open sandwich, from back to front.</summary>
        public RectTransform[] OpenParts => new[] { openPart, (RectTransform)breadFront.transform };

        private Vector2 rootPosition;
        private Vector2 lidPosition;
        private Coroutine popRoutine;

        private void Awake()
        {
            rootPosition = sandwichRoot.anchoredPosition;
            lidPosition = breadTop.anchoredPosition;
            ResetPresentation();
            HideBread(false);
        }

        /// <summary>Undoes everything <see cref="PlayServeRoutine"/> moved or faded.</summary>
        public void ResetPresentation()
        {
            sandwichRoot.anchoredPosition = rootPosition;
            sandwichRoot.localScale = Vector3.one;
            sandwichGroup.alpha = 1f;
            openPart.localScale = Vector3.one;
            breadTop.gameObject.SetActive(false);
        }

        /// <param name="invite">Ask the player for a new baguette; false while it is carried or in the oven.</param>
        public void HideBread(bool invite)
        {
            SetBreadParts(false, false);
            emptyHint.SetActive(invite);
        }

        /// <summary>Shows the uncut baguette.</summary>
        public void ShowWholeBread() => ShowBread(false);

        /// <summary>Shows the baguette cut open, ready for fillings.</summary>
        public void ShowOpenBread() => ShowBread(true);

        public void SetBreadColors(Color crust, Color crumb)
        {
            foreach (Graphic graphic in crustGraphics) graphic.color = crust;
            crumbGraphic.color = crumb;
        }

        /// <summary>Closes the sandwich and hands it up to the customer.</summary>
        public IEnumerator PlayServeRoutine()
        {
            breadTop.gameObject.SetActive(true);
            yield return UITween.Run(0.28f, t =>
            {
                breadTop.anchoredPosition = lidPosition + Vector2.up * (260f * (1f - UITween.EaseOutBack(t)));
                openPart.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.5f, t), 1f);
            });
            yield return new WaitForSeconds(0.18f);
            yield return UITween.Run(0.35f, t =>
            {
                float eased = UITween.EaseInOut(t);
                sandwichRoot.anchoredPosition = rootPosition + Vector2.up * (430f * eased);
                sandwichRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, eased);
                sandwichGroup.alpha = 1f - Mathf.InverseLerp(0.7f, 1f, t);
            });
        }

        private void ShowBread(bool open)
        {
            SetBreadParts(true, open);
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(UITween.Pop(sandwichRoot, 0.85f, 0.22f));
        }

        private void SetBreadParts(bool visible, bool open)
        {
            openPart.gameObject.SetActive(visible && open);
            breadFront.SetActive(visible && open);
            breadWhole.SetActive(visible && !open);
            if (visible) emptyHint.SetActive(false);
        }
    }
}
