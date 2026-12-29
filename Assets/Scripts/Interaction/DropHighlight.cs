using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Pulsing outline marking where the carried object can be dropped.</summary>
    public class DropHighlight : MonoBehaviour
    {
        [SerializeField] private Image outline;
        [SerializeField] private Color idleColor = new Color32(0xFF, 0xD2, 0x3F, 0xFF);
        [SerializeField] private Color hoverColor = new Color32(0x4C, 0xC9, 0x50, 0xFF);

        private Coroutine routine;
        private bool hovered;

        private void Awake() => outline.enabled = false;

        public void Show()
        {
            hovered = false;
            outline.enabled = true;
            if (routine == null) routine = StartCoroutine(PulseRoutine());
        }

        public void SetHovered(bool value) => hovered = value;

        public void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            outline.enabled = false;
        }

        private IEnumerator PulseRoutine()
        {
            for (float time = 0f; ; time += Time.deltaTime)
            {
                Color color = hovered ? hoverColor : idleColor;
                color.a = hovered ? 1f : 0.65f + 0.35f * Mathf.Sin(time * 7f);
                outline.color = color;
                yield return null;
            }
        }
    }
}
