using UnityEngine;

namespace BanhMi
{
    /// <summary>Allows a single drag at a time and can abort it from anywhere.</summary>
    public class DragCoordinator : MonoBehaviour
    {
        private DragHandle active;
        private bool blocked;

        public bool IsDragging => active != null;

        /// <summary>While blocked no drag can start; blocking also cancels the current one.</summary>
        public bool Blocked
        {
            get => blocked;
            set
            {
                blocked = value;
                if (blocked) CancelActive();
            }
        }

        public bool TryClaim(DragHandle handle)
        {
            if (blocked || active != null) return false;
            active = handle;
            return true;
        }

        public void Release(DragHandle handle)
        {
            if (active == handle) active = null;
        }

        public void CancelActive()
        {
            if (active != null) active.Cancel();
        }

        // A phone call or notification can swallow the finger-up event, so never keep a drag across it.
        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelActive();
        }
    }
}
