using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Swaps the left half of the counter between the bread and the cutting board.</summary>
    public class StationSwitcher : MonoBehaviour
    {
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private CookingManager cooking;
        [SerializeField] private CanvasGroup[] sandwichGroups;
        [SerializeField] private CanvasGroup[] cuttingGroups;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;

        private void OnEnable()
        {
            interaction.StationChanged += Show;
            button.onClick.AddListener(Toggle);
            Show(interaction.Station);
        }

        private void OnDisable()
        {
            interaction.StationChanged -= Show;
            button.onClick.RemoveListener(Toggle);
        }

        private void Toggle()
        {
            if (cooking.IsLocked) return;
            interaction.ShowStation(interaction.Station == CookingStation.Sandwich
                ? CookingStation.Cutting : CookingStation.Sandwich);
        }

        private void Show(CookingStation station)
        {
            bool cutting = station == CookingStation.Cutting;
            foreach (CanvasGroup group in sandwichGroups) SetVisible(group, !cutting);
            foreach (CanvasGroup group in cuttingGroups) SetVisible(group, cutting);
            label.text = cutting ? "Về bánh mì" : "Thớt";
        }

        // Stations stay active, so their animations and state are never interrupted.
        private static void SetVisible(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
        }
    }
}
