using System.Collections.Generic;
using UnityEngine;

namespace BanhMi
{
    /// <summary>Saved in assets as numbers, so only append.</summary>
    public enum ShopType
    {
        BasicCart,
        UpgradedCart,
        Stall,
        Shop,
        Brand
    }

    /// <summary>
    /// Name and appearance of one stage of the business. Price, requirements and improvements are the
    /// levels of the upgrade at <see cref="ProgressionData.StageUpgrade"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopStage", menuName = "Banh Mi/Shop Stage")]
    public class ShopStageData : ScriptableObject
    {
        [SerializeField] private ShopType type;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, Tooltip("Shown when the stage is offered and reached.")] private List<string> features = new List<string>();

        [Header("Appearance. An empty field keeps what the scene shows.")]
        [SerializeField] private Sprite previewImage;
        [SerializeField, Tooltip("Behind the customer. 1440 x 1400.")] private Sprite background;
        [SerializeField, Tooltip("The table. Sliced like Environment/counter.")] private Sprite counter;

        public ShopType Type => type;
        public string DisplayName => displayName;
        public string Description => description;
        public IReadOnlyList<string> Features => features;
        public Sprite PreviewImage => previewImage;
        public Sprite Background => background;
        public Sprite Counter => counter;
    }
}
