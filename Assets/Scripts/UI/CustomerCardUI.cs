using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>One customer in the list of the customer book.</summary>
    public class CustomerCardUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text visitsText;
        [SerializeField] private RelationshipBarUI relationship;

        public CustomerData Customer { get; private set; }

        public event Action<CustomerData> Clicked;

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);

        public void Setup(CustomerData customer)
        {
            Customer = customer;
            name = "Customer_" + customer.Id;
            portrait.sprite = customer.NeutralSprite;
        }

        /// <param name="record">Null when the player never met this customer.</param>
        public void Show(RegularCustomerConfig config, CustomerRuntimeData record)
        {
            bool met = record != null;
            button.interactable = met;
            portrait.color = met ? Color.white : RecipeCardUI.LockedTint;
            nameText.text = met ? Customer.DisplayName : CustomerFormat.Unknown;
            levelText.text = met ? config.GetLevel(config.GetLevelFor(record.points)).displayName : "Chưa gặp";
            visitsText.text = met ? $"Ghé {record.totalVisits} lần, gần nhất ngày {record.lastVisitDay}" : "Mở quán đều đặn để gặp người này";
            relationship.gameObject.SetActive(met);
            if (met) relationship.Show(config, record.points);
        }

        private void HandleClick() => Clicked?.Invoke(Customer);
    }
}
