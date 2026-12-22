using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SanBuQi.Presentation
{
    internal enum Glyph { Play, Book, Cup, Gem, Settings, Help, Quit, Replay, Next, Save, Pause, Heart }

    // 静态绘景只解码一次。旧构建缺少美术文件时，保留纯色和文字入口。
    internal static class MoonArt
    {
        private static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        private static readonly Sprite[] icons = new Sprite[12];
        private static Sprite surface, outline;

        public static Sprite Picture(string name)
        {
            if (pictures.TryGetValue(name, out var found) && (found != null || ReferenceEquals(found, null))) return found;
            var path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Scenery", name);
            Sprite sprite = null;
            try
            {
                if (File.Exists(path))
                {
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
                    {
                        name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
                    };
                    bool relic = name == "Relics.png" || name.StartsWith("Relic-", StringComparison.Ordinal);
                    if (texture.LoadImage(File.ReadAllBytes(path), !relic))
                    {
                        if (relic) SharpenRelicMips(texture);
                        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                            Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                    }
                    else UnityEngine.Object.Destroy(texture);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { Debug.LogWarning("绘景读取失败 " + name); }
            pictures[name] = sprite;
            return sprite;
        }

        // 只在载入时增强缩小层的局部对比。保留原图、透明边缘和色相，不把锐化叠加到下一层。
        private static void SharpenRelicMips(Texture2D texture)
        {
            for (int level = 1; level < texture.mipmapCount; level++)
            {
                int w = texture.width >> level, h = texture.height >> level;
                if (h < 16) break;
                var src = texture.GetPixels32(level);
                var dst = (Color32[])src.Clone();
                float gain = h < 96 ? .76f : h < 320 ? .48f : .30f;
                for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    var c = src[i];
                    if (c.a < 245 || src[i-1].a < 220 || src[i+1].a < 220 ||
                        src[i-w].a < 220 || src[i+w].a < 220) continue;
                    float mean = .25f * (Luma(src[i-1]) + Luma(src[i+1]) + Luma(src[i-w]) + Luma(src[i+w]));
                    int d = Mathf.RoundToInt(Mathf.Clamp((Luma(c) - mean) * gain, -32, 32));
                    dst[i] = new Color32((byte)Mathf.Clamp(c.r+d, 0, 255), (byte)Mathf.Clamp(c.g+d, 0, 255),
                        (byte)Mathf.Clamp(c.b+d, 0, 255), c.a);
                }
                texture.SetPixels32(dst, level);
            }
            texture.Apply(false, true);
            static float Luma(Color32 c) => .299f * c.r + .587f * c.g + .114f * c.b;
        }

        public static Sprite Symbol(Glyph glyph)
        {
            int i = (int)glyph;
            if (icons[i] != null) return icons[i];
            var sheet = Picture("Symbols.png");
            if (sheet == null) return null;
            return icons[i] = Sprite.Create(sheet.texture, new Rect(i * 96, 0, 96, 96), Vector2.one * .5f, 96, 0, SpriteMeshType.FullRect);
        }

        // 九宫格切片让不同宽高的对话框共用一条细边，避免逐个按钮堆叠装饰物。
        public static Sprite Surface => surface != null ? surface : surface = Slice(false);
        public static Sprite Outline => outline != null ? outline : outline = Slice(true);

        private static Sprite Slice(bool stroke)
        {
            const int n = 96;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x - 47.5f) - 24);
                    float dy = Mathf.Max(0, Mathf.Abs(y - 47.5f) - 24);
                    float d = 24 - Mathf.Sqrt(dx * dx + dy * dy);
                    float coverage = Mathf.Clamp01(d + .5f);
                    if (stroke) coverage *= Mathf.Clamp01(2.7f - d);
                    float value = stroke ? 1 : .91f + .09f * y / n;
                    pixels[y * n + x] = new Color(value, value, value, coverage);
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(pixels);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 25);
        }
    }
}
