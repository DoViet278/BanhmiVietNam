using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    /// <summary>Loads the real Gameplay scene and offers player-like actions.</summary>
    public abstract class GameplayTestBase
    {
        /// <summary>Pieces of every ingredient that most tests start with.</summary>
        protected const int TestStock = 30;

        protected CookingManager Cooking;
        protected InventoryManager Inventory;
        protected GameProgress Progress;
        protected MoneyManager Money;
        protected IngredientPlacementController Placement;
        protected BreadSurface Bread;
        protected BreadToastingController Toasting;
        protected VirtualPointer Pointer;
        protected GameManager Game;
        protected TutorialManager Tutorial;

        private InputSettings.BackgroundBehavior savedBackground;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditorInput;

        [UnitySetUp]
        public IEnumerator SetUpScene()
        {
            // Tests must also work while the Editor window is not focused.
            Application.runInBackground = true;
            savedBackground = InputSystem.settings.backgroundBehavior;
            savedEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            // Never touch the save of someone who also plays the game on this computer.
            // One folder per process, because several test runs may work at the same time.
            SaveFile.FolderOverride = System.IO.Path.Combine(Application.temporaryCachePath,
                "BanhMiTests" + System.Diagnostics.Process.GetCurrentProcess().Id);
            // The same for the sound switches, which are kept outside the save.
            SoundSettings.KeyPrefix = "test" + System.Diagnostics.Process.GetCurrentProcess().Id + ".sound.";
            ForgetSoundSettings();
            // The previous test's game may still have an automatic save waiting.
            var previous = Object.FindFirstObjectByType<SaveManager>();
            if (previous != null) Object.DestroyImmediate(previous);
            SaveFile.Delete();
            yield return LoadGame();
            UsePointer(PointerKind.Touch);
            yield return StartState();
        }

        /// <summary>Opens the game like after a fresh start of the app.</summary>
        protected IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Game = Object.FindFirstObjectByType<GameManager>();
            Tutorial = Object.FindFirstObjectByType<TutorialManager>();
            Cooking = Object.FindFirstObjectByType<CookingManager>();
            Inventory = Object.FindFirstObjectByType<InventoryManager>();
            Progress = Object.FindFirstObjectByType<GameProgress>();
            Money = Object.FindFirstObjectByType<MoneyManager>();
            Placement = Object.FindFirstObjectByType<IngredientPlacementController>();
            Toasting = Object.FindFirstObjectByType<BreadToastingController>();
            Bread = Object.FindFirstObjectByType<BreadSurface>(FindObjectsInactive.Include);
            // Days with chance events would make every test about several days different each time.
            Object.FindFirstObjectByType<DailyEventManager>().PickEvents = false;
            // SaveManager.Start loads or begins the game during the first frame.
            yield return null;
        }

        /// <summary>Most tests start with an open stall. Story tests override this.</summary>
        protected virtual IEnumerator StartState()
        {
            Tutorial.Skip();
            foreach (IngredientData ingredient in Object.FindFirstObjectByType<IngredientShopManager>().Ingredients)
            {
                Inventory.Add(ingredient, TestStock);
            }
            Game.OpenForBusiness();
            yield return new WaitForSeconds(0.5f);
        }

        [TearDown]
        public void TearDownPointer()
        {
            ForgetSoundSettings();
            Pointer?.RemoveDevice();
            Pointer = null;
            InputSystem.settings.backgroundBehavior = savedBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorInput;
        }

        private static void ForgetSoundSettings()
        {
            PlayerPrefs.DeleteKey(SoundSettings.KeyPrefix + "music");
            PlayerPrefs.DeleteKey(SoundSettings.KeyPrefix + "effects");
        }

        protected void UsePointer(PointerKind kind)
        {
            Pointer?.RemoveDevice();
            Pointer = new VirtualPointer(kind);
        }

        protected IngredientButtonUI Button(string id)
        {
            return Object.FindObjectsByType<IngredientButtonUI>(FindObjectsSortMode.None)
                .First(button => button.Ingredient.Id == id);
        }

        protected IngredientData Ingredient(string id) => Button(id).Ingredient;

        protected static Vector2 Center(Component target) => Center(target.gameObject);

        protected static Vector2 Center(GameObject target)
        {
            var rect = (RectTransform)target.transform;
            return ToScreen(rect.TransformPoint(rect.rect.center));
        }

        /// <summary>Screen position of a point on the bread face, in the face's own units from its centre.</summary>
        protected Vector2 OnBread(float x, float y) => ToScreen(Bread.Rect.TransformPoint(new Vector3(x, y)));

        /// <summary>Works for overlay canvases and for canvases drawn by a camera.</summary>
        protected static Vector2 ToScreen(Vector3 world)
        {
            Canvas canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, world);
        }

        protected IEnumerator DropOnBread(string id, float x = 0f, float y = 0f)
        {
            yield return Pointer.Drag(Center(Button(id)), OnBread(x, y));
        }

        protected IEnumerator Tap(string objectName) => Pointer.Tap(Center(GameObject.Find(objectName)));

        protected static string TextOf(string objectName) => GameObject.Find(objectName).GetComponent<TMP_Text>().text;

        protected static void AssertNear(Vector2 expected, Vector2 actual, float tolerance = 4f)
        {
            Assert.Less(Vector2.Distance(expected, actual), tolerance, $"Expected {expected} but was {actual}");
        }

        /// <summary>Three long strokes with one knife load.</summary>
        protected IEnumerator SpreadEvenly(string id)
        {
            yield return Pointer.Press(Center(GameObject.Find("KnifeRest")));
            yield return Pointer.MoveTo(Center(Button(id)));
            // Approach from outside, so the load is not wasted on the way in.
            yield return Pointer.MoveTo(OnBread(-430, 72));
            yield return Pointer.MoveTo(OnBread(330, 72), 16);
            yield return Pointer.MoveTo(OnBread(330, 0));
            yield return Pointer.MoveTo(OnBread(-340, 0), 16);
            yield return Pointer.MoveTo(OnBread(-330, -68));
            yield return Pointer.MoveTo(OnBread(330, -68), 16);
            yield return Pointer.Release();
        }

        /// <summary>Fills and serves the current order without gestures, for tests about the business.</summary>
        protected IEnumerator ServeOrder(bool correct = true)
        {
            OrderData order = Object.FindFirstObjectByType<OrderManager>().CurrentOrder;
            if (correct)
            {
                foreach (RecipeIngredient item in order.Ingredients)
                {
                    for (int i = 0; i < item.quantity; i++)
                    {
                        Assert.AreEqual(CookingResult.Success, Cooking.AddIngredient(item.ingredient), item.ingredient.Id);
                    }
                }
            }
            else Assert.AreEqual(CookingResult.Success, Cooking.AddIngredient(Ingredient("coriander")));
            int served = Progress.CustomersServed;
            Assert.AreEqual(CookingResult.Success, Cooking.CompleteOrder());
            for (float waited = 0f; Progress.CustomersServed == served && waited < 5f; waited += Time.deltaTime) yield return null;
            Assert.AreEqual(served + 1, Progress.CustomersServed);
        }

        /// <summary>Closes the result screen and waits for the next customer or the end of the day.</summary>
        protected IEnumerator ContinueToNext()
        {
            yield return WaitUntil(() => Game.IsShowingResult);
            yield return new WaitForSeconds(0.3f);
            yield return Tap("ContinueButton");
            yield return WaitUntil(() => !Game.IsServing);
        }

        /// <summary>Confirms the messages about new recipes.</summary>
        protected IEnumerator CloseNewRecipes(int expected)
        {
            for (int i = 0; i < expected; i++)
            {
                yield return WaitUntil(() => GameObject.Find("NewRecipeButton") != null);
                yield return new WaitForSeconds(0.4f);
                yield return Tap("NewRecipeButton");
                yield return null;
            }
            Assert.IsNull(GameObject.Find("NewRecipeButton"));
        }

        protected IEnumerator WaitUntil(System.Func<bool> condition, float seconds = 6f)
        {
            for (float waited = 0f; !condition() && waited < seconds; waited += Time.deltaTime) yield return null;
            Assert.IsTrue(condition(), "Condition was not reached in time");
        }

        /// <summary>Cucumber slices are only made by cutting, so tests that skip gestures stock them directly.</summary>
        protected void AddSlices(int count) => Inventory.Add(Ingredient("cucumber").PreparedForm, count);

        protected IEnumerator ToastFor(float seconds)
        {
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return new WaitForSeconds(seconds);
            yield return Pointer.Drag(Center(GameObject.Find("Oven")), Center(GameObject.Find("SandwichStation")));
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Cuts four slices of this thickness.</summary>
        protected IEnumerator CutSlices(float thickness)
        {
            yield return Pointer.Drag(Center(Button("cucumber")), Center(GameObject.Find("CuttingStation")));
            yield return new WaitForSeconds(0.3f);
            var cutting = Object.FindFirstObjectByType<CucumberCuttingController>();
            for (int i = 0; i < 4; i++)
            {
                float x = cutting.CutEnd - thickness;
                yield return Pointer.Drag(ToScreen(cutting.View.Rect.TransformPoint(new Vector3(x, 110))),
                    ToScreen(cutting.View.Rect.TransformPoint(new Vector3(x, -110))));
            }
        }

        /// <summary>Toasts the bread briefly, which is enough to open it.</summary>
        protected IEnumerator PrepareBread()
        {
            yield return Pointer.Drag(Center(GameObject.Find("BreadWhole")), Center(GameObject.Find("Oven")));
            yield return Pointer.Drag(Center(GameObject.Find("Oven")), Center(GameObject.Find("SandwichStation")));
            // Let the bread settle, so positions on it are final.
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Toasting.IsReadyForFillings, "Bread should be open on the board");
        }
    }
}
