using UnityEngine;
using UnityEngine.UI;

namespace BanhMi
{
    /// <summary>
    /// Draws one spread on the bread. Each spread has its own layer; the texture is only touched
    /// where the knife moved.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class SpreadLayer : MonoBehaviour
    {
        private const float UnitsPerPixel = 2.5f;

        [SerializeField] private RawImage image;
        [SerializeField] private IngredientData ingredient;
        [SerializeField] private BreadSurface bread;

        private SpreadMask mask;
        private Texture2D texture;
        private Color32[] pixels;
        private float[] grain;

        public IngredientData Ingredient => ingredient;
        public float Coverage => Mask.Coverage;
        public float Consistency => Mask.GetConsistency();
        public float Distribution => Mask.GetDistribution();
        public float Thickness => Mask.GetThickness();
        /// <summary>1 once the target coverage of the ingredient is reached.</summary>
        public float Progress => Mathf.Clamp01(Mask.Coverage / ingredient.Spread.targetCoverage);

        private SpreadMask Mask
        {
            get
            {
                if (mask == null) Initialize();
                return mask;
            }
        }

        private void Awake()
        {
            if (mask == null) Initialize();
        }

        // The bread starts hidden, so this object may be used before Unity ever calls Awake on it.
        private void Initialize()
        {
            Rect rect = bread.Rect.rect;
            int width = Mathf.RoundToInt(rect.width / UnitsPerPixel);
            int height = Mathf.RoundToInt(rect.height / UnitsPerPixel);
            mask = new SpreadMask(width, height, bread.ContainsNormalized);
            pixels = new Color32[width * height];
            grain = BuildGrain(width, height);
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Spread_" + ingredient.Id,
                wrapMode = TextureWrapMode.Clamp
            };
            image.texture = texture;
            Redraw(new RectInt(0, 0, width, height));
        }

        private void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }

        /// <param name="from">Start in the local space of the bread face.</param>
        /// <param name="to">End in the local space of the bread face.</param>
        public void Stroke(Vector2 from, Vector2 to)
        {
            Vector2 origin = bread.Rect.rect.min;
            Redraw(Mask.Stroke((from - origin) / UnitsPerPixel, (to - origin) / UnitsPerPixel,
                ingredient.Spread.brushRadius / UnitsPerPixel));
        }

        public void Scale(float factor)
        {
            Mask.Scale(factor);
            Redraw(new RectInt(0, 0, mask.Width, mask.Height));
        }

        private void Redraw(RectInt area)
        {
            SpreadProfile profile = ingredient.Spread;
            for (int y = area.yMin; y < area.yMax; y++)
            {
                for (int x = area.xMin; x < area.xMax; x++)
                {
                    int index = y * mask.Width + x;
                    float amount = mask.GetAmount(x, y);
                    // Thin edges use the shade colour, which reads as a soft outline.
                    float body = Mathf.Clamp01((amount - 0.35f) / 0.35f) * grain[index];
                    Color color = Color.Lerp(profile.shade, profile.color, body);
                    color.a = Mathf.SmoothStep(0f, 1f, (amount - 0.12f) / 0.2f);
                    pixels[index] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private float[] BuildGrain(int width, int height)
        {
            var result = new float[width * height];
            var random = new System.Random(ingredient.Id.Length);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Long horizontal streaks, like knife marks.
                    float streak = 0.72f + 0.28f * Mathf.PerlinNoise(x * 0.03f + 7f, y * 0.32f);
                    bool speckle = random.NextDouble() < ingredient.Spread.speckles * 0.12f;
                    result[y * width + x] = speckle ? 0.1f : streak;
                }
            }
            return result;
        }
    }
}
