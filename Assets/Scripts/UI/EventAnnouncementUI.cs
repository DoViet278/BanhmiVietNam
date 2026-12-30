using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Presents the new events of the morning, all of them on one page. It waits for the story and for other
    /// messages. Events that were confirmed once never come back, also after loading.
    /// </summary>
    public class EventAnnouncementUI : MonoBehaviour
    {
        [SerializeField] private DailyEventManager events;
        [SerializeField] private GameManager game;
        [SerializeField] private TutorialManager tutorial;
        [SerializeField] private ReputationLevelUpUI levelUp;
        [SerializeField] private RecipeUnlockedUI newRecipe;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField, Tooltip("Height of everything around the cards.")] private float frameHeight = 340f;
        [SerializeField, Tooltip("With more cards, the list scrolls.")] private float maximumHeight = 1270f;
        [SerializeField] private EventCardListUI cards;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button continueButton;

        private readonly List<DailyEventRuntimeData> shown = new List<DailyEventRuntimeData>();
        private Coroutine waiting;

        private bool MustWait => tutorial.IsRunning || levelUp.IsBusy || newRecipe.IsBusy || game.IsServing;

        private void Awake() => root.SetActive(false);

        private void OnEnable()
        {
            events.Changed += HandleChanged;
            game.NewGameStarted += Hide;
            continueButton.onClick.AddListener(HandleContinue);
        }

        private void OnDisable()
        {
            events.Changed -= HandleChanged;
            game.NewGameStarted -= Hide;
            continueButton.onClick.RemoveListener(HandleContinue);
            waiting = null;
        }

        private List<DailyEventRuntimeData> GetNews() => events.ActiveEvents.Where(item => !item.isAnnounced).ToList();

        private void HandleChanged()
        {
            if (waiting == null && shown.Count == 0 && GetNews().Count > 0) waiting = StartCoroutine(ShowWhenQuiet());
        }

        private IEnumerator ShowWhenQuiet()
        {
            // At least one frame, so messages of the same moment can open first.
            do yield return null;
            while (MustWait);
            waiting = null;

            shown.Clear();
            shown.AddRange(GetNews());
            if (shown.Count == 0) yield break;
            titleText.text = shown.Count > 1 ? "Hôm nay có sự kiện!" : "Sự kiện hôm nay";
            interaction.SetPaused(this, true);
            interaction.PlaySound(GameSound.EventAnnounced);
            root.SetActive(true);
            cards.Show(shown);
            var list = (RectTransform)cards.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(maximumHeight, frameHeight + list.rect.height));
            yield return UITween.Pop(window, 0.8f, 0.22f);
        }

        private void HandleContinue()
        {
            var confirmed = new List<DailyEventRuntimeData>(shown);
            Hide();
            foreach (DailyEventRuntimeData item in confirmed) events.MarkAnnounced(item);
        }

        private void Hide()
        {
            shown.Clear();
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }
    }
}
