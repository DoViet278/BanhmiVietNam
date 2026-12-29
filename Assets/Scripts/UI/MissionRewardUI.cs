using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>A row of pictures and amounts: money, reputation and ingredients.</summary>
    public class MissionRewardUI : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount;
        }

        [SerializeField, Tooltip("One per kind of reward. Kinds without a slot are not shown.")] private Slot[] slots = Array.Empty<Slot>();
        [SerializeField] private Sprite moneyIcon;
        [SerializeField] private Sprite reputationIcon;
        [SerializeField] private Color reputationColor = new Color32(0xFF, 0xB8, 0x1C, 0xFF);

        private int used;

        public void Show(MissionReward reward)
        {
            used = 0;
            if (reward.money > 0) Add(moneyIcon, Color.white, MoneyFormat.Vnd(reward.money));
            if (reward.reputation > 0) Add(reputationIcon, reputationColor, "+" + reward.reputation);
            foreach (IngredientReward item in reward.ingredients)
            {
                if (item.ingredient != null) Add(item.ingredient.Icon, Color.white, "x" + item.amount);
            }
            for (int i = used; i < slots.Length; i++) slots[i].root.SetActive(false);
        }

        private void Add(Sprite icon, Color color, string amount)
        {
            if (used >= slots.Length) return;
            Slot slot = slots[used++];
            slot.root.SetActive(true);
            slot.icon.sprite = icon;
            slot.icon.color = color;
            slot.amount.text = amount;
        }
    }
}
