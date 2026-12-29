using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>A button that fires once per tap and keeps firing while it is held.</summary>
    [RequireComponent(typeof(Button))]
    public class HoldRepeatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Min(0.1f)] private float firstDelay = 0.4f;
        [SerializeField, Min(0.02f)] private float interval = 0.09f;

        private Button button;
        private Coroutine routine;
        private bool repeated;

        public event Action Fired;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(HandleClick);
        }

        private void OnDisable() => Stop();

        public void OnPointerDown(PointerEventData eventData)
        {
            repeated = false;
            if (button.interactable) routine = StartCoroutine(RepeatRoutine());
        }

        public void OnPointerUp(PointerEventData eventData) => Stop();

        public void OnPointerExit(PointerEventData eventData) => Stop();

        // The click at the end of a long press must not count once more.
        private void HandleClick()
        {
            if (!repeated) Fired?.Invoke();
        }

        private IEnumerator RepeatRoutine()
        {
            yield return new WaitForSecondsRealtime(firstDelay);
            var wait = new WaitForSecondsRealtime(interval);
            while (button.interactable)
            {
                repeated = true;
                Fired?.Invoke();
                yield return wait;
            }
        }

        private void Stop()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
        }
    }
}
