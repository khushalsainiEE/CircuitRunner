using UnityEditor;
using UnityEngine;

namespace CircuitRunner.EditorTools
{
    // Any PNG dropped into Resources/Art is imported as crisp pixel art: 16 pixels per tile,
    // no smoothing, no compression.
    public class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
        }

        // Pixel fonts render sharp instead of smoothed.
        void OnPreprocessAsset()
        {
            if (assetImporter is TrueTypeFontImporter font && assetPath.Replace('\\', '/').Contains("/Resources/Fonts/"))
                font.fontRenderingMode = FontRenderingMode.HintedRaster;
        }
    }
}
