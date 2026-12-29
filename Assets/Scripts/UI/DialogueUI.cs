using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Speech box with a portrait. A tap completes the line, the next tap continues.</summary>
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform box;
        [SerializeField] private Button tapArea;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text lineText;
        [SerializeField, Min(1f)] private float charactersPerSecond = 55f;

        private bool tapped;

        public bool IsOpen => root.activeSelf;

        private void Awake() => root.SetActive(false);

        private void OnEnable() => tapArea.onClick.AddListener(HandleTap);

        private void OnDisable() => tapArea.onClick.RemoveListener(HandleTap);

        /// <summary>Runs until the player has read every line. Start it on the caller, so it can be stopped.</summary>
        public IEnumerator Play(DialogueLine[] lines, int money = 0)
        {
            if (lines == null || lines.Length == 0) yield break;

            interaction.SetPaused(this, true);
            root.SetActive(true);
            CustomerData previousSpeaker = null;
            foreach (DialogueLine line in lines)
            {
                yield return ShowLine(line, money, line.speaker != previousSpeaker);
                previousSpeaker = line.speaker;
            }
            Hide();
        }

        public void Hide()
        {
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private IEnumerator ShowLine(DialogueLine line, int money, bool newSpeaker)
        {
            if (line.speaker != null)
            {
                nameText.text = line.speaker.DisplayName;
                portrait.sprite = line.happy ? line.speaker.HappySprite : line.speaker.NeutralSprite;
            }
            portrait.enabled = line.speaker != null;
            lineText.text = line.text.Replace("{money}", MoneyFormat.Vnd(money));
            lineText.maxVisibleCharacters = 0;
            tapped = false;
            if (newSpeaker) yield return UITween.Pop(box, 0.85f, 0.18f);

            lineText.ForceMeshUpdate();
            int length = lineText.textInfo.characterCount;
            for (float shown = 0f; shown < length && !tapped; shown += charactersPerSecond * Time.deltaTime)
            {
                lineText.maxVisibleCharacters = Mathf.FloorToInt(shown);
                yield return null;
            }
            lineText.maxVisibleCharacters = int.MaxValue;

            tapped = false;
            while (!tapped) yield return null;
        }

        private void HandleTap() => tapped = true;
    }
}
