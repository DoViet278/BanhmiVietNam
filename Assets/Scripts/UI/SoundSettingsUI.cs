using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>The two switches for music and effects in the settings window.</summary>
    public class SoundSettingsUI : MonoBehaviour
    {
        [SerializeField] private SoundSettings settings;
        [SerializeField] private Button musicButton;
        [SerializeField] private TMP_Text musicText;
        [SerializeField] private Button effectsButton;
        [SerializeField] private TMP_Text effectsText;
        [SerializeField] private Color onColor = new Color32(0x3E, 0x8E, 0x41, 0xFF);
        [SerializeField] private Color offColor = new Color32(0x8A, 0x7A, 0x6A, 0xFF);

        private void OnEnable()
        {
            musicButton.onClick.AddListener(ToggleMusic);
            effectsButton.onClick.AddListener(ToggleEffects);
            settings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            musicButton.onClick.RemoveListener(ToggleMusic);
            effectsButton.onClick.RemoveListener(ToggleEffects);
            settings.Changed -= Refresh;
        }

        private void ToggleMusic() => settings.SetMusic(!settings.MusicOn);

        private void ToggleEffects() => settings.SetEffects(!settings.EffectsOn);

        private void Refresh()
        {
            Show(musicButton, musicText, "Nhạc nền", settings.MusicOn);
            Show(effectsButton, effectsText, "Âm thanh", settings.EffectsOn);
        }

        private void Show(Button button, TMP_Text label, string caption, bool on)
        {
            label.text = $"{caption}: {(on ? "Bật" : "Tắt")}";
            button.image.color = on ? onColor : offColor;
        }
    }
}
