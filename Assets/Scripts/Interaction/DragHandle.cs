using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Makes a UI graphic draggable by mouse or touch and forwards the gesture to its owner.
    /// The coordinator guarantees that only one handle is active at a time, whichever finger is used.
    /// </summary>
    public class DragHandle : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler
    {
        [SerializeField] private DragCoordinator coordinator;
        [SerializeField, Tooltip("Start on the first movement instead of after the EventSystem drag threshold.")]
        private bool startImmediately;

        private Func<PointerEventData, bool> tryBegin;
        private Action<PointerEventData> moved;
        private Action<PointerEventData> ended;
        private Action cancelled;
        private int pointerId;

        public bool IsActive { get; private set; }

        /// <summary>
        /// Connects the gesture to its owner. <paramref name="onTryBegin"/> may refuse the drag.
        /// Every accepted drag finishes with exactly one of <paramref name="onEnded"/> or <paramref name="onCancelled"/>.
        /// </summary>
        public void Bind(Func<PointerEventData, bool> onTryBegin, Action<PointerEventData> onMoved,
            Action<PointerEventData> onEnded, Action onCancelled)
        {
            tryBegin = onTryBegin;
            moved = onMoved;
            ended = onEnded;
            cancelled = onCancelled;
        }

        /// <summary>For handles created at runtime, which cannot have a scene reference in their prefab.</summary>
        public void SetCoordinator(DragCoordinator value) => coordinator = value;

        /// <summary>Aborts the gesture. Later events from the same finger are ignored.</summary>
        public void Cancel()
        {
            if (!IsActive) return;
            Finish();
            cancelled?.Invoke();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (startImmediately) eventData.useDragThreshold = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (IsActive || tryBegin == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (coordinator == null || !coordinator.TryClaim(this)) return;

            IsActive = true;
            pointerId = eventData.pointerId;
            if (!tryBegin(eventData)) Finish();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsActive && eventData.pointerId == pointerId) moved?.Invoke(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsActive || eventData.pointerId != pointerId) return;
            Finish();
            ended?.Invoke(eventData);
        }

        private void OnDisable() => Cancel();

        private void Finish()
        {
            IsActive = false;
            coordinator.Release(this);
        }
    }
}
