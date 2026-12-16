using UnityEditor;
using UnityEngine;

// Gambar di Assets/Resources/PanelHari dan Transisi diimpor tajam (tanpa kompresi) secara otomatis.
public class ImporPanelHari : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/PanelHari/") && !assetPath.StartsWith("Assets/Resources/Transisi/")
            && !assetPath.StartsWith("Assets/Resources/Kalah/") && !assetPath.StartsWith("Assets/Resources/Menang/")
            && !assetPath.StartsWith("Assets/Resources/Jeda/")) return;

        TextureImporter imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = true;
        imp.mipMapBias = -0.4f;
        imp.filterMode = FilterMode.Trilinear;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 2048;
    }
}
