using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace BanhMi.Tests
{
    public enum PointerKind { Touch, Mouse }

    /// <summary>
    /// Feeds real Input System devices, so gestures travel the same path as on a phone or in the
    /// Editor: device, UI input module, raycast, drag events.
    /// </summary>
    public class VirtualPointer
    {
        private readonly PointerKind kind;
        private readonly int touchId;
        private readonly InputDevice device;
        private Vector2 position;

        public VirtualPointer(PointerKind kind, int touchId = 1, VirtualPointer shareDeviceWith = null)
        {
            this.kind = kind;
            this.touchId = touchId;
            if (shareDeviceWith != null) device = shareDeviceWith.device;
            else device = kind == PointerKind.Touch ? InputSystem.AddDevice<Touchscreen>() : InputSystem.AddDevice<Mouse>();
        }

        public void RemoveDevice()
        {
            if (device.added) InputSystem.RemoveDevice(device);
        }

        public IEnumerator Press(Vector2 at)
        {
            position = at;
            // A mouse has to arrive before it can click; a finger starts by touching.
            if (kind == PointerKind.Mouse)
            {
                Send(false, TouchPhase.Moved);
                yield return null;
            }
            Send(true, TouchPhase.Began);
            yield return null;
            yield return null;
        }

        public IEnumerator MoveTo(Vector2 target, int steps = 8)
        {
            Vector2 start = position;
            for (int i = 1; i <= steps; i++)
            {
                position = Vector2.Lerp(start, target, i / (float)steps);
                Send(true, TouchPhase.Moved);
                yield return null;
            }
        }

        public IEnumerator Release()
        {
            Send(false, TouchPhase.Ended);
            yield return null;
            yield return null;
        }

        public IEnumerator Tap(Vector2 at)
        {
            yield return Press(at);
            yield return Release();
        }

        public IEnumerator Drag(Vector2 from, params Vector2[] path)
        {
            yield return Press(from);
            foreach (Vector2 point in path) yield return MoveTo(point);
            yield return Release();
        }

        private void Send(bool pressed, TouchPhase phase)
        {
            if (kind == PointerKind.Touch)
            {
                InputSystem.QueueStateEvent(device, new TouchState { touchId = touchId, phase = phase, position = position });
            }
            else
            {
                InputSystem.QueueStateEvent(device, new MouseState { position = position }.WithButton(MouseButton.Left, pressed));
            }
        }
    }
}
