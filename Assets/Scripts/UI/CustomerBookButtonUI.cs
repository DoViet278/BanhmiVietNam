using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>Opens the customer book.</summary>
    public class CustomerBookButtonUI : MonoBehaviour
    {
        [SerializeField] private CustomerBookUI book;
        [SerializeField] private Button button;

        private void OnEnable() => button.onClick.AddListener(book.Open);

        private void OnDisable() => button.onClick.RemoveListener(book.Open);
    }
}
