using BeatSaberMarkupLanguage;
using EnhancedStreamChat.Configuration;
using EnhancedStreamChat.Graphics;
using EnhancedStreamChat.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Zenject;

namespace EnhancedStreamChat.Chat
{
    public class ESCFontManager : IInitializable
    {
        private static readonly string FontPath = Path.Combine(Environment.CurrentDirectory, "UserData", "ESC");
        private static readonly string FontAssetPath = Path.Combine(Environment.CurrentDirectory, "UserData", "FontAssets");
        private static readonly string MainFontPath = Path.Combine(FontAssetPath, "Main");
        private static readonly string FallBackFontPath = Path.Combine(FontAssetPath, "FallBack");
        private PluginConfig _pluginConfig;

        [Inject]
        public void Constact(PluginConfig pluginConfig)
        {
            this._pluginConfig = pluginConfig;
        }

        public bool IsInitialized { get; private set; } = false;

        private TMP_FontAsset _mainFont = null;
        private bool _ownsMainFont = false;

        public TMP_FontAsset MainFont
        {
            get
            {
                if (this._mainFont == null) {
                    return null;
                }
                _ = BeatSaberUtils.ApplyNoGlowShader(this._mainFont);
                return this._mainFont;
            }
            private set => this._mainFont = value;
        }

        private List<TMP_FontAsset> _fallbackFonts = new List<TMP_FontAsset>();
        public List<TMP_FontAsset> FallBackFonts
        {
            get
            {
                foreach (var font in this._fallbackFonts) {
                    if (font != null) {
                        _ = BeatSaberUtils.ApplyNoGlowShader(font);
                    }
                }
                return this._fallbackFonts;
            }
            private set => this._fallbackFonts = value;
        }
        public EnhancedFontInfo FontInfo { get; private set; } = null;
        public void Initialize()
        {
            _ = SharedCoroutineStarter.Instance.StartCoroutine(this.CreateChatFont());
        }
        public IEnumerator CreateChatFont()
        {
            this.IsInitialized = false;
            yield return new WaitWhile(() => BeatSaberUtils.TMPNoGlowFontShader == null || BeatSaberUtils.ReferenceFontMaterial == null);
            var fontName = this.ResolveFontName();
            try {
                this.PrepareLocalMainFont(fontName);
            }
            catch (Exception e) {
                Logger.Error(e);
            }
            if (this._mainFont == null) {
                yield return new WaitWhile(() => !FontManager.IsInitialized);
            }
            try {
                this.BuildRemainingFonts(fontName);
            }
            catch (Exception e) {
                Logger.Error(e);
            }
            finally {
                this.IsInitialized = true;
            }
        }

        private string ResolveFontName()
        {
            var fontName = this._pluginConfig.SystemFontName;
            if (string.IsNullOrEmpty(fontName)) {
                fontName = "Segoe UI";
            }
            return fontName;
        }

        /// <summary>
        /// Clears previous fonts and loads the main font from local UserData sources
        /// (FontAssets/Main bundle or ESC font file). Does not require BSML's FontManager.
        /// </summary>
        private void PrepareLocalMainFont(string fontName)
        {
            if (this._mainFont != null && this._ownsMainFont) {
                UnityEngine.Object.Destroy(this._mainFont);
            }
            this._mainFont = null;
            this._ownsMainFont = false;
            foreach (var font in this._fallbackFonts) {
                if (font != null) {
                    UnityEngine.Object.Destroy(font);
                }
            }
            this._fallbackFonts.Clear();
            this.FontInfo = null;

            if (!Directory.Exists(FontPath)) {
                _ = Directory.CreateDirectory(FontPath);
            }
            if (!Directory.Exists(MainFontPath)) {
                _ = Directory.CreateDirectory(MainFontPath);
            }
            if (!Directory.Exists(FallBackFontPath)) {
                _ = Directory.CreateDirectory(FallBackFontPath);
            }

            // 1. Main font from UserData/FontAssets/Main/*.assets
            var mainFonts = new List<TMP_FontAsset>();
            foreach (var filename in Directory.EnumerateFiles(MainFontPath, "*.assets", SearchOption.TopDirectoryOnly)) {
                LoadFontsFromBundle(filename, mainFonts, stopAfterFirst: true);
                if (mainFonts.Count > 0) {
                    break;
                }
            }
            if (mainFonts.Count > 0) {
                this._mainFont = mainFonts[0];
                this._ownsMainFont = true;
            }

            // 2. Main font from UserData/ESC/*
            if (this._mainFont == null) {
                foreach (var fontFile in Directory.EnumerateFiles(FontPath, "*", SearchOption.TopDirectoryOnly)) {
                    try {
                        var font = new Font(fontFile);
                        font.RequestCharactersInTexture(JPAll.JPText);
                        font.name = Path.GetFileNameWithoutExtension(fontFile);
                        if (font.name.ToLower() == fontName.ToLower()) {
                            var created = TMP_FontAsset.CreateFontAsset(font, 90, 6, GlyphRenderMode.SDFAA, 8192, 8192);
                            if (created != null) {
                                created.ReadFontAssetDefinition();
                                if (BeatSaberUtils.EnsureFontMaterial(created)) {
                                    this._mainFont = created;
                                    this._ownsMainFont = true;
                                    break;
                                }
                                Logger.Warn($"Font '{fontFile}' has no usable material; skipping it.");
                                UnityEngine.Object.Destroy(created);
                            }
                        }
                    }
                    catch (Exception e) {
                        Logger.Error(e);
                    }
                }
            }

        }

        /// <summary>
        /// Resolves the main font via BSML/OS fonts when no local main font was found, then loads
        /// the fallback fonts and creates the font info.
        /// </summary>
        private void BuildRemainingFonts(string fontName)
        {
            // 3. Main font from BSML / OS fonts
            if (this._mainFont == null) {
                if (BeatSaberUtils.TryGetTMPFontByFamily(fontName, out var systemFont) && systemFont != null) {
                    this._mainFont = systemFont;
                }
                else {
                    Logger.Error($"Could not find font {fontName}! Falling back to Segoe UI");
                    fontName = "Segoe UI";
                    if (BeatSaberUtils.TryGetTMPFontByFamily(fontName, out systemFont) && systemFont != null) {
                        this._mainFont = systemFont;
                    }
                    else {
                        Logger.Error("Could not find Segoe UI! Falling back to BSML main text font.");
                        var mainTextFont = BeatSaberUI.MainTextFont;
                        if (mainTextFont != null) {
                            this._mainFont = mainTextFont;
                        }
                        else {
                            Logger.Error("No usable font is available.");
                        }
                    }
                }
            }

            // Fallback fonts from UserData/FontAssets/FallBack/*.assets
            foreach (var fallbackFontPath in Directory.EnumerateFiles(FallBackFontPath, "*.assets")) {
                LoadFontsFromBundle(fallbackFontPath, this._fallbackFonts, stopAfterFirst: false);
            }
            // Fallback fonts from OS Meiryo
            foreach (var osFontPath in Font.GetPathsToOSFonts()) {
                if (Path.GetFileNameWithoutExtension(osFontPath).ToLower() != "meiryo") {
                    continue;
                }
                try {
                    var meiryo = new Font(osFontPath)
                    {
                        name = Path.GetFileNameWithoutExtension(osFontPath)
                    };
                    var meiryoAsset = TMP_FontAsset.CreateFontAsset(meiryo);
                    if (meiryoAsset == null) {
                        continue;
                    }
                    if (BeatSaberUtils.EnsureFontMaterial(meiryoAsset)) {
                        this._fallbackFonts.Add(meiryoAsset);
                    }
                    else {
                        Logger.Warn($"OS fallback font '{osFontPath}' has no usable material; skipping it.");
                        UnityEngine.Object.Destroy(meiryoAsset);
                    }
                }
                catch (Exception e) {
                    Logger.Error(e);
                }
            }

            if (this._mainFont != null) {
                this.FontInfo = new EnhancedFontInfo(this._mainFont);
            }
        }

        /// <summary>
        /// Loads TMP_FontAsset(s) from an asset bundle, rebuilding their materials and copying atlas
        /// textures (BSML CopyFontAsset pattern) before the bundle is unloaded.
        /// The file stream is kept open until all assets have been loaded and copied.
        /// </summary>
        private static void LoadFontsFromBundle(string path, List<TMP_FontAsset> results, bool stopAfterFirst)
        {
            FileStream? stream = null;
            AssetBundle? bundle = null;
            try {
                stream = File.OpenRead(path);
                bundle = AssetBundle.LoadFromStream(stream);
                if (bundle == null) {
                    return;
                }
                foreach (var bundleItem in bundle.GetAllAssetNames()) {
                    var asset = bundle.LoadAsset<TMP_FontAsset>(Path.GetFileNameWithoutExtension(bundleItem));
                    if (asset == null) {
                        continue;
                    }
                    if (!BeatSaberUtils.TryNormalizeFontAsset(asset)) {
                        Logger.Warn($"Font asset '{bundleItem}' in '{Path.GetFileName(path)}' could not be used (invalid material/atlas); skipping it.");
                        UnityEngine.Object.Destroy(asset);
                        continue;
                    }
                    results.Add(asset);
                    if (stopAfterFirst) {
                        break;
                    }
                }
            }
            catch (Exception e) {
                Logger.Error(e);
            }
            finally {
                bundle?.Unload(false);
                stream?.Dispose();
            }
        }
    }
}
