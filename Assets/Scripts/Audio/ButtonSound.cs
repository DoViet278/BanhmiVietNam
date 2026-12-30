using System;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Lets a button be heard. Cards are created while playing and cannot know the player in the scene,
    /// so the click is announced to whoever plays sounds.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        [SerializeField] private GameSound sound = GameSound.ButtonTap;

        private Button button;

        public static event Action<GameSound> Clicked;

        private void Awake() => button = GetComponent<Button>();

        private void OnEnable() => button.onClick.AddListener(HandleClick);

        private void OnDisable() => button.onClick.RemoveListener(HandleClick);

        private void HandleClick() => Clicked?.Invoke(sound);
    }
}
