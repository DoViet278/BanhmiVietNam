using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class StoryTests : GameplayTestBase
    {
        protected override IEnumerator StartState()
        {
            yield return new WaitForSeconds(0.9f);
        }

        /// <summary>Taps through every line of the open dialogue.</summary>
        private IEnumerator ReadDialogue()
        {
            var dialogue = Object.FindFirstObjectByType<DialogueUI>();
            for (float waited = 0f; !dialogue.IsOpen && waited < 3f; waited += Time.deltaTime) yield return null;
            Assert.IsTrue(dialogue.IsOpen, "A dialogue should open");
            for (int taps = 0; dialogue.IsOpen && taps < 30; taps++)
            {
                yield return Tap("TapArea");
                yield return new WaitForSeconds(0.05f);
            }
            Assert.IsFalse(dialogue.IsOpen);
        }

        [UnityTest]
        public IEnumerator NewPlayer_SeesStoryDialogueAndCapital([Values] PointerKind kind)
        {
            UsePointer(kind);
            Assert.AreEqual(GamePhase.Preparing, Game.Phase);
            Assert.IsNotNull(GameObject.Find("WelcomePage"));
            yield return Tap("StartButton");
            yield return ReadDialogue();
            yield return new WaitForSeconds(1.5f);

            Assert.IsNotNull(GameObject.Find("CapitalPage"));
            Assert.AreEqual(MoneyFormat.Vnd(Money.Balance), TextOf("CapitalAmount"));
            Assert.Greater(Money.Balance, 0);
            yield return Tap("TakeMoneyButton");
            yield return null;
            Assert.IsNull(GameObject.Find("CapitalPage"));
            Assert.AreNotEqual(TutorialStage.Welcome, Tutorial.Stage);
        }

        [UnityTest]
        public IEnumerator ShoppingTutorial_LeadsToAnOpenStall()
        {
            Tutorial.Begin(TutorialStage.Shopping);
            var highlight = Object.FindFirstObjectByType<TutorialHighlightUI>(FindObjectsInactive.Include);
            int balance = Money.Balance;
            for (float waited = 0f; Game.Phase != GamePhase.Open && waited < 25f; waited += 0.35f)
            {
                // A player who only ever taps the dialogue or the marked control must get through.
                if (GameObject.Find("TapArea") != null) yield return Tap("TapArea");
                else if (highlight.Target != null) yield return Pointer.Tap(Center(highlight.Target));
                yield return new WaitForSeconds(0.3f);
            }
            Assert.AreEqual(GamePhase.Open, Game.Phase);
            Assert.Less(Money.Balance, balance);
            Assert.IsTrue(Object.FindFirstObjectByType<IngredientShopManager>().CanContinue());
        }

        [UnityTest]
        public IEnumerator FirstOrderTutorial_GuidesToTheFirstSale()
        {
            yield return base.StartState();
            var highlight = Object.FindFirstObjectByType<TutorialHighlightUI>(FindObjectsInactive.Include);
            var evaluator = Object.FindFirstObjectByType<CookingProgressEvaluator>();
            var cutting = Object.FindFirstObjectByType<CucumberCuttingController>();
            int balance = Money.Balance;
            Tutorial.Begin(TutorialStage.FirstOrder);
            yield return new WaitForSeconds(0.8f);
            yield return ReadDialogue();

            for (int guard = 0; Tutorial.Stage != TutorialStage.Done && guard < 60; guard++)
            {
                yield return new WaitForSeconds(0.12f);
                if (GameObject.Find("TapArea") != null)
                {
                    yield return ReadDialogue();
                    yield return null;
                    yield return null;
                }
                CookingStep step = evaluator.CurrentStep;
                if (highlight.Target == null && step.Kind != CookingStepKind.WaitForToast && step.Kind != CookingStepKind.Cut
                    && step.Kind != CookingStepKind.Served) Assert.Fail("Nothing is marked for " + step.Text);
                switch (step.Kind)
                {
                    case CookingStepKind.Toast: yield return Pointer.Drag(Center(highlight.Target), Center(GameObject.Find("Oven"))); break;
                    case CookingStepKind.TakeBreadOut:
                        yield return Pointer.Drag(Center(highlight.Target), Center(GameObject.Find("SandwichStation")));
                        yield return new WaitForSeconds(0.3f);
                        break;
                    case CookingStepKind.Spread: yield return SpreadEvenly(step.Ingredient.Id); break;
                    case CookingStepKind.Place: yield return Pointer.Drag(Center(highlight.Target), OnBread(-240 + guard * 53 % 480, 0)); break;
                    case CookingStepKind.FetchCucumber: yield return Pointer.Drag(Center(highlight.Target), Center(GameObject.Find("CuttingStation"))); break;
                    case CookingStepKind.Cut:
                        for (int i = 0; i < 4; i++)
                        {
                            float x = cutting.CutEnd - 42f;
                            yield return Pointer.Drag(ToScreen(cutting.View.Rect.TransformPoint(new Vector3(x, 110))),
                                ToScreen(cutting.View.Rect.TransformPoint(new Vector3(x, -110))));
                        }
                        Object.FindFirstObjectByType<CookingInteractionManager>().ShowStation(CookingStation.Sandwich);
                        break;
                    case CookingStepKind.Serve: yield return Pointer.Tap(Center(highlight.Target)); break;
                }
            }
            Assert.AreEqual(TutorialStage.Done, Tutorial.Stage);
            Assert.Greater(Money.Balance, balance);
            Assert.IsNull(GameObject.Find("TapArea"), "The result is shown before the story goes on");
            yield return ContinueToNext();
            // Both closing dialogues follow each other directly.
            yield return ReadDialogue();
            yield return WaitUntil(() => !Tutorial.IsRunning);
            Assert.IsFalse(Tutorial.IsRunning);
            Assert.IsNull(highlight.Target);
        }

        [UnityTest]
        public IEnumerator SkippingTheTutorial_StillShowsTheCapital()
        {
            yield return Tap("SkipTutorialButton");
            yield return new WaitForSeconds(1.5f);
            yield return Tap("TakeMoneyButton");
            yield return null;
            Assert.AreEqual(TutorialStage.Done, Tutorial.Stage);
            Assert.IsFalse(Tutorial.IsRunning);
        }

        [UnityTest]
        public IEnumerator Highlight_OnlyLetsTheTargetThrough()
        {
            yield return base.StartState();
            var highlight = Object.FindFirstObjectByType<TutorialHighlightUI>(FindObjectsInactive.Include);
            highlight.Show((RectTransform)GameObject.Find("StationButton").transform, true);
            yield return null;

            yield return Tap("SettingsButton");
            Assert.IsNull(GameObject.Find("Popup"), "Everything else is blocked");
            yield return Tap("StationButton");
            Assert.AreEqual(CookingStation.Cutting, Object.FindFirstObjectByType<CookingInteractionManager>().Station);
            highlight.Hide();
            yield return Tap("SettingsButton");
            Assert.IsNotNull(GameObject.Find("Popup"));
        }

        [UnityTest]
        public IEnumerator Dialogue_PausesTheOven()
        {
            yield return base.StartState();
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            var interaction = Object.FindFirstObjectByType<CookingInteractionManager>();
            interaction.SetPaused(this, true);
            float heated = Toasting.HeatedSeconds;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(heated, Toasting.HeatedSeconds);
            interaction.SetPaused(this, false);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(Toasting.HeatedSeconds, heated);
        }
    }
}
