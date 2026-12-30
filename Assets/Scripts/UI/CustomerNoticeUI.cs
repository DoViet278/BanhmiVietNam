using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Announces what happens between the shop and its regular customers. It only follows events, and
    /// loading raises none of them, so nothing is repeated after a restart.
    /// </summary>
    public class CustomerNoticeUI : MonoBehaviour
    {
        [SerializeField] private RegularCustomerManager regulars;
        [SerializeField] private NoticeBannerUI banner;

        private void OnEnable()
        {
            regulars.CustomerDiscovered += HandleDiscovered;
            regulars.CustomerReturned += HandleReturned;
            regulars.LevelChanged += HandleLevelChanged;
            regulars.RewardClaimed += HandleRewardClaimed;
            regulars.FavoriteDiscovered += HandleFavoriteDiscovered;
            regulars.PreferenceDiscovered += HandlePreferenceDiscovered;
        }

        private void OnDisable()
        {
            regulars.CustomerDiscovered -= HandleDiscovered;
            regulars.CustomerReturned -= HandleReturned;
            regulars.LevelChanged -= HandleLevelChanged;
            regulars.RewardClaimed -= HandleRewardClaimed;
            regulars.FavoriteDiscovered -= HandleFavoriteDiscovered;
            regulars.PreferenceDiscovered -= HandlePreferenceDiscovered;
        }

        private void HandleDiscovered(CustomerData customer) =>
            banner.Show(customer.NeutralSprite, "Lần đầu gặp nhau", customer.DisplayName);

        private void HandleReturned(CustomerData customer)
        {
            bool isStranger = regulars.GetLevel(customer) <= 1;
            banner.Show(customer.HappySprite, "Khách ghé lại quán",
                isStranger ? customer.DisplayName : $"{customer.DisplayName} · {regulars.GetLevelData(customer).displayName}");
        }

        private void HandleLevelChanged(RelationshipChange change)
        {
            // Falling back is visible in the customer book. A sign for it would only be discouraging.
            if (change.NewLevel <= change.OldLevel) return;
            banner.Show(change.Customer.HappySprite, $"{change.Customer.DisplayName} thân với quán hơn!",
                regulars.Config.GetLevel(change.NewLevel).displayName, GameSound.RegularFriend);
        }

        private void HandleRewardClaimed(CustomerData customer, int level)
        {
            string gift = MissionFormat.Reward(regulars.Config.GetLevel(level).reward);
            if (!string.IsNullOrEmpty(gift)) banner.Show(customer.HappySprite, $"{customer.DisplayName} tặng quán", gift);
        }

        private void HandleFavoriteDiscovered(CustomerData customer, RecipeData recipe) =>
            banner.Show(recipe.Icon, $"Món ruột của {customer.DisplayName}", recipe.DisplayName);

        private void HandlePreferenceDiscovered(CustomerData customer, IngredientPreference preference) =>
            banner.Show(preference.ingredient.Icon, $"Biết thêm về {customer.DisplayName}", CustomerFormat.Taste(preference));
    }
}
