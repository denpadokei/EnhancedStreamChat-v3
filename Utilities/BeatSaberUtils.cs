using BeatSaberMarkupLanguage;
using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace EnhancedStreamChat.Utilities
{
    public static class BeatSaberUtils
    {
        private static Material s_noGlow;
        public static Material UINoGlowMaterial => s_noGlow ??= Resources.FindObjectsOfTypeAll<Material>().Where(m => m.name == "UINoGlow").FirstOrDefault();

        private static Shader s_tmpNoGlowFontShader;
        public static Shader TMPNoGlowFontShader
        {
            get
            {
                if (s_tmpNoGlowFontShader == null) {
                    var mainTextFont = BeatSaberUI.MainTextFont;
                    if (mainTextFont != null && mainTextFont.material != null) {
                        s_tmpNoGlowFontShader = mainTextFont.material.shader;
                    }
                }
                return s_tmpNoGlowFontShader;
            }
        }

        /// <summary>
        /// The BSML material used as the reference when rebuilding a font's material.
        /// Mirrors BSML's flat UI font material (a copy of the game's main UI font material with CURVED disabled).
        /// </summary>
        public static Material ReferenceFontMaterial
        {
            get
            {
                if (BeatSaberUI.MainFlatUIFontMaterial != null) {
                    return BeatSaberUI.MainFlatUIFontMaterial;
                }
                if (BeatSaberUI.MainUIFontMaterial != null) {
                    return BeatSaberUI.MainUIFontMaterial;
                }
                var mainTextFont = BeatSaberUI.MainTextFont;
                return mainTextFont != null ? mainTextFont.material : null;
            }
        }

        private static readonly FieldInfo s_atlasTextureField = typeof(TMP_FontAsset).GetField("m_AtlasTexture", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        // DaNike to the rescue 
        public static bool TryGetTMPFontByFamily(string family, out TMP_FontAsset font)
        {
            font = null;
            if (FontManager.TryGetTMPFontByFamily(family, out var asset) && asset != null) {
                _ = ApplyNoGlowShader(asset);
                font = asset;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Applies the game's no-glow TMP shader to the font material when available.
        /// </summary>
        public static bool ApplyNoGlowShader(TMP_FontAsset font)
        {
            if (font == null) {
                return false;
            }
            var material = font.material;
            var shader = TMPNoGlowFontShader;
            if (material == null || shader == null) {
                return false;
            }
            if (material.shader != shader) {
                material.shader = shader;
            }
            return true;
        }

        /// <summary>
        /// Ensures the font has a usable material. Fonts created by TMP already have their own material;
        /// for fonts with a null material (e.g. loaded from an old asset bundle) the material is rebuilt
        /// from the BSML reference material following BSML's <c>BeatSaberUI.CopyFontAsset</c> pattern.
        /// </summary>
        public static bool EnsureFontMaterial(TMP_FontAsset font)
        {
            if (font == null) {
                return false;
            }
            if (font.material == null) {
                return TryNormalizeFontAsset(font);
            }
            _ = ApplyNoGlowShader(font);
            return true;
        }

        /// <summary>
        /// Rebuilds a font asset's material and copies its atlas textures so they are independent of
        /// the source asset bundle lifetime. Follows BSML's <c>BeatSaberUI.CopyFontAsset</c> /
        /// <c>CopyTextures</c> / <c>CopyTexture</c> implementation.
        /// </summary>
        public static bool TryNormalizeFontAsset(TMP_FontAsset font)
        {
            if (font == null) {
                return false;
            }
            if (s_atlasTextureField == null) {
                Logger.Error("Could not locate TMP_FontAsset.m_AtlasTexture; cannot rebuild font material.");
                return false;
            }
            var referenceMaterial = ReferenceFontMaterial;
            if (referenceMaterial == null || referenceMaterial.shader == null) {
                Logger.Warn($"BSML reference font material is unavailable; cannot rebuild material for font '{font.name}'.");
                return false;
            }

            var originalTextures = font.atlasTextures;
            if (originalTextures == null || originalTextures.Length == 0) {
                var single = font.atlasTexture;
                originalTextures = single != null ? new[] { single } : null;
            }
            if (originalTextures == null || originalTextures.Length == 0) {
                Logger.Warn($"Font asset '{font.name}' has no atlas textures; cannot rebuild material.");
                return false;
            }

            var newTextures = new Texture2D[originalTextures.Length];
            var allTexturesValid = true;
            for (var i = 0; i < originalTextures.Length; i++) {
                var source = originalTextures[i];
                if (source == null || source.width <= 0 || source.height <= 0) {
                    allTexturesValid = false;
                    break;
                }
                try {
                    newTextures[i] = CopyTexture(source, $"{font.name} Atlas {i}");
                }
                catch (Exception e) {
                    Logger.Warn($"Failed to copy atlas texture {i} of font '{font.name}': {e.Message}");
                    allTexturesValid = false;
                    break;
                }
            }
            if (!allTexturesValid) {
                foreach (var texture in newTextures) {
                    if (texture != null) {
                        UnityEngine.Object.Destroy(texture);
                    }
                }
                Logger.Warn($"Font asset '{font.name}' has an unusable atlas texture; cannot rebuild material.");
                return false;
            }

            var originalAtlas = font.atlasTexture;
            var currentAtlasIndex = originalAtlas != null ? Array.IndexOf(originalTextures, originalAtlas) : 0;
            if (currentAtlasIndex < 0 || currentAtlasIndex >= newTextures.Length || newTextures[currentAtlasIndex] == null) {
                currentAtlasIndex = 0;
            }
            var newAtlas = newTextures[currentAtlasIndex];

            try {
                var material = new Material(referenceMaterial)
                {
                    name = font.name + " Atlas Material"
                };
                var shader = TMPNoGlowFontShader;
                if (shader != null && material.shader != shader) {
                    material.shader = shader;
                }
                material.SetTexture("_MainTex", newAtlas);
                font.atlasTextures = newTextures;
                s_atlasTextureField.SetValue(font, newAtlas);
                font.material = material;
            }
            catch (Exception e) {
                Logger.Warn($"Failed to rebuild material for font '{font.name}': {e.Message}");
                foreach (var texture in newTextures) {
                    if (texture != null) {
                        UnityEngine.Object.Destroy(texture);
                    }
                }
                return false;
            }

            try {
                font.ReadFontAssetDefinition();
            }
            catch (Exception e) {
                Logger.Warn($"ReadFontAssetDefinition failed for font '{font.name}': {e.Message}");
            }
            return true;
        }

        private static Texture2D CopyTexture(Texture2D texture, string newName)
        {
            var shouldCopy = texture != null && texture.width > 0 && texture.height > 0;
            var newTexture = new Texture2D(
                shouldCopy ? texture.width : 1,
                shouldCopy ? texture.height : 1,
                texture != null ? texture.graphicsFormat : GraphicsFormat.R8G8B8A8_UNorm,
                texture != null ? texture.mipmapCount : 1,
                TextureCreationFlags.DontInitializePixels | TextureCreationFlags.DontUploadUponCreate)
            {
                name = newName
            };
            if (shouldCopy) {
                UnityEngine.Graphics.CopyTexture(texture, newTexture);
            }
            return newTexture;
        }
    }
}
