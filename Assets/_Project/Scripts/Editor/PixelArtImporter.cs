using UnityEditor;
using UnityEngine;

namespace IstenmeyenMiras.Editor
{
    /// <summary>
    /// Applies pixel-art import settings to textures under Assets/_Project/Art/Sprites/ on their first import only,
    /// so per-file overrides made in the Inspector are kept.
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        /// <summary>Folder whose textures are treated as pixel art.</summary>
        public const string SpriteRoot = "Assets/_Project/Art/Sprites/";
        /// <summary>16 px = 1 tile = 1 unit.</summary>
        public const float PixelsPerUnit = 16f;

        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace("\\", "/").StartsWith(SpriteRoot, System.StringComparison.OrdinalIgnoreCase)) return;
            var importer = assetImporter as TextureImporter;
            if (importer == null || !importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            // Single: the sprite always covers the whole image. Unity 6 defaulted new files to Multiple, whose stored rect
            // outlives a resize and then drops the sprite (floor foundations, 2026-12-05).
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
    }
}
