using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Keeps the individual slices and hands them out one by one. How many there are is decided by
    /// the inventory; the bowl only remembers how thick each one is.
    /// </summary>
    public class SliceBowl : MonoBehaviour, IQualityDataSource
    {
        private const int VisibleSlices = 14;

        [SerializeField] private InventoryManager inventory;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private IngredientData sliceIngredient;
        [SerializeField] private CuttingSettings settings;
        [SerializeField] private DragHandle handle;
        [SerializeField] private RectTransform container;
        [SerializeField] private CucumberSlice slicePrefab;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private Vector2 pileSize = new Vector2(84f, 24f);

        private readonly List<CucumberSlice> slices = new List<CucumberSlice>();
        private readonly List<float> usedThicknesses = new List<float>();
        private Coroutine popRoutine;

        public IngredientData SliceIngredient => sliceIngredient;
        public IReadOnlyList<CucumberSlice> Slices => slices;
        /// <summary>Slices taken out for the current sandwich.</summary>
        public IReadOnlyList<float> UsedThicknesses => usedThicknesses;

        private void Awake()
        {
            handle.Bind(TryBeginDrag, interaction.MoveIngredientDrag, interaction.EndIngredientDrag,
                interaction.CancelIngredientDrag);
            Refresh();
        }

        private void OnEnable()
        {
            inventory.QuantityChanged += HandleQuantityChanged;
            cooking.SandwichCleared += usedThicknesses.Clear;
        }

        private void OnDisable()
        {
            inventory.QuantityChanged -= HandleQuantityChanged;
            cooking.SandwichCleared -= usedThicknesses.Clear;
        }

        public void WriteQualityData(CookingQualityData data)
        {
            data.SliceIngredient = sliceIngredient;
            data.SliceThicknesses = new List<float>(usedThicknesses);
        }

        public void AddCutSlice(float thickness, Vector3 worldStart)
        {
            CucumberSlice slice = Spawn(thickness);
            slice.FlyFrom(worldStart, RandomPosition(), RandomAngle());
            inventory.Add(sliceIngredient);
        }

        private bool TryBeginDrag(PointerEventData pointer)
        {
            if (slices.Count > 0) return interaction.BeginIngredientDrag(sliceIngredient, pointer);
            interaction.ShowHint("Cắt dưa leo trước đã");
            return false;
        }

        private void HandleQuantityChanged(IngredientData ingredient, int amount)
        {
            if (ingredient != sliceIngredient) return;

            while (slices.Count > amount)
            {
                CucumberSlice top = slices[slices.Count - 1];
                usedThicknesses.Add(top.Thickness);
                slices.RemoveAt(slices.Count - 1);
                Destroy(top.gameObject);
            }
            while (slices.Count < amount)
            {
                // Returned from the sandwich.
                float thickness = settings.IdealThickness;
                if (usedThicknesses.Count > 0)
                {
                    thickness = usedThicknesses[usedThicknesses.Count - 1];
                    usedThicknesses.RemoveAt(usedThicknesses.Count - 1);
                }
                Spawn(thickness).SetRestPose(RandomPosition(), RandomAngle());
            }
            Refresh();
        }

        private CucumberSlice Spawn(float thickness)
        {
            CucumberSlice slice = Instantiate(slicePrefab, container);
            slice.Setup(thickness);
            slices.Add(slice);
            return slice;
        }

        private void Refresh()
        {
            for (int i = 0; i < slices.Count; i++) slices[i].gameObject.SetActive(i >= slices.Count - VisibleSlices);
            countLabel.text = "x" + slices.Count;
            if (popRoutine != null) StopCoroutine(popRoutine);
            if (isActiveAndEnabled) popRoutine = StartCoroutine(UITween.Punch(countLabel.transform, 0.3f));
        }

        private Vector2 RandomPosition()
        {
            return new Vector2(Random.Range(-0.5f, 0.5f) * pileSize.x, Random.Range(-0.5f, 0.5f) * pileSize.y);
        }

        private static float RandomAngle() => Random.Range(-25f, 25f);
    }
}
