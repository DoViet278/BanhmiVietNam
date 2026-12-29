using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Shows the stage of the shop and its equipment in the scene. All sprites come from
    /// <see cref="ShopStageData"/> and <see cref="UpgradeData"/>; a missing one keeps the original picture.
    /// </summary>
    public class ShopVisuals : MonoBehaviour
    {
        [Serializable]
        private class UpgradePicture
        {
            public UpgradeData upgrade;
            public Image image;
            [Tooltip("For decorations that do not exist before the first level.")] public bool hiddenAtStart;
            [NonSerialized] public Sprite original;
        }

        [SerializeField] private ShopUpgradeManager upgrades;
        [SerializeField] private Image background;
        [SerializeField] private Image counter;
        [SerializeField] private List<UpgradePicture> pictures = new List<UpgradePicture>();

        private Sprite originalBackground;
        private Sprite originalCounter;

        private void Awake()
        {
            originalBackground = background.sprite;
            originalCounter = counter.sprite;
            foreach (UpgradePicture picture in pictures) picture.original = picture.image.sprite;
        }

        private void OnEnable()
        {
            upgrades.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => upgrades.Changed -= Refresh;

        private void Refresh()
        {
            ShopStageData stage = upgrades.Stage;
            background.sprite = stage != null && stage.Background != null ? stage.Background : originalBackground;
            counter.sprite = stage != null && stage.Counter != null ? stage.Counter : originalCounter;
            foreach (UpgradePicture picture in pictures)
            {
                int level = upgrades.GetLevel(picture.upgrade);
                Sprite sprite = picture.upgrade != null ? picture.upgrade.GetSceneSprite(level) : null;
                picture.image.sprite = sprite != null ? sprite : picture.original;
                picture.image.enabled = !picture.hiddenAtStart || sprite != null;
            }
        }
    }
}
