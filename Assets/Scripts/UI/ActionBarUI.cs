using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Reset Sandwich and Complete Order buttons.</summary>
    public class ActionBarUI : MonoBehaviour
    {
        [SerializeField] private CookingManager cooking;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button completeButton;

        private void OnEnable()
        {
            resetButton.onClick.AddListener(HandleReset);
            completeButton.onClick.AddListener(HandleComplete);
            cooking.SandwichCompleted += HandleSandwichCompleted;
            cooking.SandwichCleared += HandleSandwichCleared;
        }

        private void OnDisable()
        {
            resetButton.onClick.RemoveListener(HandleReset);
            completeButton.onClick.RemoveListener(HandleComplete);
            cooking.SandwichCompleted -= HandleSandwichCompleted;
            cooking.SandwichCleared -= HandleSandwichCleared;
        }

        private void HandleReset() => cooking.ResetSandwich();

        private void HandleComplete() => cooking.CompleteOrder();

        // Grey the buttons out while the finished sandwich is being served.
        private void HandleSandwichCompleted() => SetInteractable(false);

        private void HandleSandwichCleared() => SetInteractable(true);

        private void SetInteractable(bool interactable)
        {
            resetButton.interactable = interactable;
            completeButton.interactable = interactable;
        }
    }
}
