using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace EnhancedStreamChat.Utilities
{
    public class GraphicUtils
    {
        // Invoke the byte[] overload through a delegate so net48 builds do not need to resolve
        // the ReadOnlySpan<byte> overload added to UnityEngine.ImageConversionModule in 1.47.
        private static readonly Func<Texture2D, byte[], bool> s_loadImage = CreateLoadImageDelegate();

        public static Texture2D? LoadTextureRaw(byte[]? file)
        {
            if (file == null || file.Length == 0) {
                return null;
            }

            var tex2D = new Texture2D(2, 2);
            return s_loadImage(tex2D, file) ? tex2D : null;
        }

        public static Texture2D? LoadTextureFromFile(string filePath)
        {
            return File.Exists(filePath) ? LoadTextureRaw(File.ReadAllBytes(filePath)) : null;
        }

        public static Texture2D? LoadTextureFromResources(string resourcePath)
        {
            return LoadTextureRaw(GetResource(Assembly.GetCallingAssembly(), resourcePath));
        }

        public static Sprite? LoadSpriteRaw(byte[] image, float pixelsPerUnit = 100.0f)
        {
            return LoadSpriteFromTexture(LoadTextureRaw(image), pixelsPerUnit);
        }

        public static Sprite? LoadSpriteFromTexture(Texture2D? spriteTexture, float pixelsPerUnit = 100.0f)
        {
            return spriteTexture != null ? Sprite.Create(spriteTexture, new Rect(0, 0, spriteTexture.width, spriteTexture.height), new Vector2(0, 0), pixelsPerUnit) : null;
        }

        public static Sprite? LoadSpriteFromFile(string filePath, float pixelsPerUnit = 100.0f)
        {
            return LoadSpriteFromTexture(LoadTextureFromFile(filePath), pixelsPerUnit);
        }

        public static Sprite? LoadSpriteFromResources(string resourcePath, float pixelsPerUnit = 100.0f)
        {
            return LoadSpriteRaw(GetResource(Assembly.GetCallingAssembly(), resourcePath), pixelsPerUnit);
        }

        public static byte[]? GetResource(Assembly asm, string resourceName)
        {
            var stream = asm.GetManifestResourceStream(resourceName);
            if (stream == null) {
                return null;
            }

            var data = new byte[stream.Length];
            _ = stream.Read(data, 0, (int)stream.Length);
            return data;
        }

        private static Func<Texture2D, byte[], bool> CreateLoadImageDelegate()
        {
            var method = typeof(ImageConversion).GetMethod(
                "LoadImage",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(Texture2D), typeof(byte[]) },
                null);
            if (method == null) {
                throw new MissingMethodException(nameof(ImageConversion), "LoadImage(Texture2D, byte[])");
            }
            return (Func<Texture2D, byte[], bool>)Delegate.CreateDelegate(typeof(Func<Texture2D, byte[], bool>), method);
        }
    }
}