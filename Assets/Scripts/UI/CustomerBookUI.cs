using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// The customer book: everybody with a profile, and one page for each person the player has met. Opening
    /// it changes nothing.
    /// </summary>
    public class CustomerBookUI : MonoBehaviour
    {
        /// <summary>In the order of the tabs.</summary>
        private enum Filter { All, New, Regular, Loyal }

        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private BusinessProgressionManager progression;
        [SerializeField] private CookingInteractionManager interaction;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform window;
        [SerializeField] private GameObject listView;
        [SerializeField] private TMP_Text countText;
        [SerializeField, Tooltip("All, new, regular, loyal.")] private Button[] tabs = Array.Empty<Button>();
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private CustomerCardUI cardPrefab;
        [SerializeField] private GameObject emptyText;
        [SerializeField] private CustomerPageUI page;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;
        [SerializeField] private Color activeTabColor = new Color32(0xE8, 0x75, 0x2A, 0xFF);
        [SerializeField] private Color otherTabColor = new Color32(0xB9, 0x9A, 0x7D, 0xFF);

        private readonly List<CustomerCardUI> cards = new List<CustomerCardUI>();
        private CustomerData selected;
        private Filter filter;

        private void Awake()
        {
            root.SetActive(false);
            foreach (CustomerData customer in regulars.Config.Regulars)
            {
                if (customer == null || !customer.IsPersistent) continue;
                CustomerCardUI card = Instantiate(cardPrefab, scroll.content);
                card.Setup(customer);
                card.Clicked += Select;
                cards.Add(card);
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                var target = (Filter)i;
                tabs[i].onClick.AddListener(() => ShowFilter(target));
            }
        }

        private void OnEnable()
        {
            regulars.Changed += Refresh;
            backButton.onClick.AddListener(HandleBack);
        }

        private void OnDisable()
        {
            regulars.Changed -= Refresh;
            backButton.onClick.RemoveListener(HandleBack);
        }

        public void Open()
        {
            selected = null;
            interaction.SetPaused(this, true);
            root.SetActive(true);
            ShowFilter(Filter.All);
            StartCoroutine(UITween.Pop(window, 0.85f, 0.2f));
        }

        private void ShowFilter(Filter target)
        {
            filter = target;
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
            Refresh();
        }

        private void Select(CustomerData customer)
        {
            selected = customer;
            Refresh();
        }

        private void HandleBack()
        {
            if (selected != null)
            {
                selected = null;
                Refresh();
                return;
            }
            root.SetActive(false);
            interaction.SetPaused(this, false);
        }

        private void Refresh()
        {
            if (!root.activeSelf) return;

            CustomerRuntimeData record = regulars.GetRecord(selected);
            // A new game can take the acquaintance away.
            if (record == null) selected = null;
            listView.SetActive(record == null);
            page.gameObject.SetActive(record != null);
            backLabel.text = record != null ? "Xem khách khác" : "Đóng sổ";
            if (record != null)
            {
                RecipeData lastRecipe = record.LastResult != null ? progression.FindRecipe(record.LastResult.recipeId) : null;
                page.Show(selected, record, regulars.Config, lastRecipe);
                return;
            }

            countText.text = $"Đã gặp {regulars.DiscoveredCount}/{cards.Count} người · {regulars.RegularCount} khách quen";
            for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == (int)filter ? activeTabColor : otherTabColor;
            foreach (CustomerCardUI card in cards)
            {
                card.gameObject.SetActive(Fits(card.Customer));
                card.Show(regulars.Config, regulars.GetRecord(card.Customer));
            }
            emptyText.SetActive(!cards.Any(card => card.gameObject.activeSelf));
        }

        private bool Fits(CustomerData customer)
        {
            if (filter == Filter.All) return true;
            if (regulars.GetRecord(customer) == null) return false;
            int level = regulars.GetLevel(customer);
            bool loyal = level >= regulars.Config.Levels.Count;
            switch (filter)
            {
                case Filter.New: return level < regulars.Config.RegularLevel;
                case Filter.Regular: return level >= regulars.Config.RegularLevel && !loyal;
                default: return loyal;
            }
        }
    }
}
