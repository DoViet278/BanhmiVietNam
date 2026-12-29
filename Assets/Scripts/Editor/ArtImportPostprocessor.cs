using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BanhMi.EditorTools
{
    /// <summary>
    /// Applies mobile UI import settings to new textures under Assets/Art. Only runs on first import,
    /// so settings changed later in the Inspector are respected.
    /// </summary>
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/Art/";

        // 9-slice borders as left, bottom, right, top.
        private static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
        {
            { "panel_round", new Vector4(40, 40, 40, 40) },
            { "panel_outline", new Vector4(40, 40, 40, 40) },
            { "highlight_ring", new Vector4(48, 48, 48, 48) },
            { "button", new Vector4(40, 54, 40, 40) },
            { "counter", new Vector4(0, 40, 0, 170) },
            { "counter_cart", new Vector4(0, 40, 0, 170) },
            { "counter_stall", new Vector4(0, 40, 0, 170) },
            { "counter_shop", new Vector4(0, 40, 0, 170) },
            { "counter_brand", new Vector4(0, 40, 0, 170) }
        };

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || !assetImporter.importSettingsMissing) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (SliceBorders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out Vector4 border))
            {
                settings.spriteBorder = border;
            }
            importer.SetTextureSettings(settings);

            foreach (string platform in new[] { "Android", "iPhone" })
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_5x5
                });
            }
        }
    }
}
