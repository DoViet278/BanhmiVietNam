using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Opens the recipe book and shows how many new recipes are waiting in it.</summary>
    public class RecipeBookButtonUI : MonoBehaviour
    {
        [SerializeField] private RecipeUnlockManager recipes;
        [SerializeField] private RecipeBookUI book;
        [SerializeField] private Button button;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text countText;

        private void OnEnable()
        {
            button.onClick.AddListener(book.Open);
            recipes.BookUpdated += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(book.Open);
            recipes.BookUpdated -= Refresh;
        }

        private void Refresh()
        {
            int count = recipes.NewCount;
            badge.SetActive(count > 0);
            countText.text = count.ToString();
        }
    }
}
