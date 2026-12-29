using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Leads a new player from the story to the first sale. It watches the real systems and waits for
    /// the player; it never buys, cooks or sells anything itself.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private MoneyManager money;
        [SerializeField] private IngredientShopManager shop;
        [SerializeField] private IngredientCatalog catalog;
        [SerializeField] private StoryData story;
        [SerializeField] private IntroScreenUI intro;
        [SerializeField] private DialogueUI dialogue;
        [SerializeField] private TutorialHighlightUI highlight;
        [SerializeField] private IngredientShopUI shopUI;
        [SerializeField] private ConfirmDialogUI confirm;
        [SerializeField] private DragCoordinator drags;
        [SerializeField] private OrderManager orders;
        [SerializeField] private CookingProgressEvaluator evaluator;
        [SerializeField] private TutorialTargets targets;

        private Coroutine routine;
        private Action<OrderData, QualityEvaluationResult> servedListener;

        public TutorialStage Stage { get; private set; }
        public bool IsRunning => routine != null;

        public event Action<TutorialStage> StageChanged;

        private void OnEnable() => game.NewGameStarted += HandleNewGameStarted;

        private void OnDisable() => game.NewGameStarted -= HandleNewGameStarted;

        private void HandleNewGameStarted() => Begin(TutorialStage.Welcome);

        /// <summary>Starts, or continues after loading, from a checkpoint.</summary>
        public void Begin(TutorialStage stage)
        {
            StopRunning();
            SetStage(stage);
            if (stage != TutorialStage.Done) routine = StartCoroutine(Run());
        }

        public void Skip()
        {
            StopRunning();
            SetStage(TutorialStage.Done);
        }

        private void StopRunning()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            StopListening();
            intro.Hide();
            dialogue.Hide();
            highlight.Hide();
        }

        private void SetStage(TutorialStage stage)
        {
            Stage = stage;
            StageChanged?.Invoke(stage);
        }

        private IEnumerator Run()
        {
            if (Stage == TutorialStage.Welcome)
            {
                yield return intro.ShowWelcome(story.welcomeText);
                bool skip = intro.SkipChosen;
                if (!skip) yield return dialogue.Play(story.afterWelcome);
                yield return intro.ShowCapital(story.capitalText, money.Balance);
                intro.Hide();
                if (skip)
                {
                    Skip();
                    yield break;
                }
                SetStage(TutorialStage.Shopping);
            }

            if (Stage == TutorialStage.Shopping)
            {
                yield return ShoppingRoutine();
                SetStage(TutorialStage.FirstOrder);
            }

            if (Stage == TutorialStage.FirstOrder && game.Phase == GamePhase.Open) yield return FirstOrderRoutine();

            routine = null;
            Skip();
        }

        private IEnumerator ShoppingRoutine()
        {
            if (game.Phase != GamePhase.Preparing) yield break;
            // After loading, the shopping may already be done.
            if (!shop.CanMakeSandwich())
            {
                yield return dialogue.Play(story.shopIntro);
                yield return Guide(() => shop.Cart.GetQuantity(catalog.DefaultBread) > 0,
                    () => shopUI.GetPlusButton(catalog.DefaultBread));
                yield return dialogue.Play(story.shopList);
                int before = shop.Cart.ItemCount;
                yield return Guide(() => shop.Cart.ItemCount > before, () => shopUI.ListButton);
                yield return dialogue.Play(story.shopBuy);
                yield return Guide(shop.CanMakeSandwich,
                    () => confirm.IsOpen ? confirm.ConfirmButton : shopUI.BuyButton);
            }
            yield return dialogue.Play(story.shopDone);
            yield return Guide(() => game.Phase == GamePhase.Open,
                () => confirm.IsOpen ? confirm.ConfirmButton : shopUI.LeaveButton);
        }

        /// <summary>
        /// Follows whatever the player does: every kind of step is explained once, and the mark always
        /// shows the next one. Nothing is blocked, because cooking needs free movement.
        /// </summary>
        private IEnumerator FirstOrderRoutine()
        {
            bool paid = false;
            void HandlePaid(OrderData order, QualityEvaluationResult result) => paid = true;
            orders.OrderCompleted += HandlePaid;
            servedListener = HandlePaid;
            yield return new WaitForSeconds(0.6f);
            yield return dialogue.Play(story.firstCustomer);

            var explained = new HashSet<CookingStepKind>();
            while (!paid && game.Phase == GamePhase.Open)
            {
                yield return null;
                // Never interrupt a gesture.
                if (drags.IsDragging || shopUI.IsOpen || confirm.IsOpen)
                {
                    highlight.Hide();
                    continue;
                }
                CookingStep step = evaluator.CurrentStep;
                DialogueLine[] lines = GetExplanation(step.Kind);
                if (lines != null && explained.Add(step.Kind))
                {
                    highlight.Hide();
                    yield return dialogue.Play(lines);
                    continue;
                }
                RectTransform target = targets.Find(step);
                if (highlight.Target != target) highlight.Show(target, false);
            }
            highlight.Hide();
            StopListening();
            if (!paid) yield break;

            // The rest only explains, so quitting now must not repeat the first order.
            SetStage(TutorialStage.Done);
            // The player reads the result first.
            while (game.IsServing) yield return null;
            yield return new WaitForSeconds(0.4f);
            highlight.Show(targets.Money, false);
            yield return dialogue.Play(story.firstSale, game.LastPayment);
            highlight.Show(targets.Shop, false);
            yield return dialogue.Play(story.restocking);
            highlight.Hide();
        }

        private DialogueLine[] GetExplanation(CookingStepKind kind)
        {
            switch (kind)
            {
                case CookingStepKind.Spread: return story.spreading;
                case CookingStepKind.Place: return story.placing;
                case CookingStepKind.FetchCucumber: return story.cutting;
                case CookingStepKind.Serve: return story.serving;
                default: return null;
            }
        }

        private void StopListening()
        {
            if (servedListener != null) orders.OrderCompleted -= servedListener;
            servedListener = null;
        }

        /// <summary>Marks a control and blocks the rest until the player has done the step.</summary>
        private IEnumerator Guide(Func<bool> done, Func<RectTransform> getTarget)
        {
            while (!done())
            {
                RectTransform target = getTarget();
                if (highlight.Target != target) highlight.Show(target, true);
                yield return null;
            }
            highlight.Hide();
        }
    }
}
