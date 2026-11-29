using System;
using System.Collections.Generic;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 占位图形都由代码画出并缓存。换正式美术时只改这里的取图方式，棋盘和界面不用动。
    public static class Shapes
    {
        private const int Size = 256;
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static bool useSprites = true;
        private static readonly Vector2[] arrow = {
            new Vector2(0, .42f), new Vector2(-.36f, .02f), new Vector2(-.13f, .02f), new Vector2(-.13f, -.42f),
            new Vector2(.13f, -.42f), new Vector2(.13f, .02f), new Vector2(.36f, .02f)
        };

        // 以下图形一个单位宽，原点在中心。箭头朝上。
        public static Sprite Block => GetSpriteOrGenerate("block", (x, y) => 1);
        public static Sprite Tile => GetSpriteOrGenerate("tile", (x, y) => Edge(RoundedBox(x, y, .46f, .09f)));
        public static Sprite BoardCell => GetSpriteOrGenerate("board-cell", (x, y) => Edge(RoundedBox(x, y, .5f, .012f)));
        public static Sprite Frame => GetSpriteOrGenerate("frame", (x, y) => Edge(Mathf.Abs(RoundedBox(x, y, .41f, .09f)) - .035f));
        public static Sprite Disc => GetSpriteOrGenerate("disc", (x, y) => Edge(Mathf.Sqrt(x * x + y * y) - .47f));
        public static Sprite Ring => GetSpriteOrGenerate("ring", (x, y) => Edge(Mathf.Abs(Mathf.Sqrt(x * x + y * y) - .40f) - .045f));
        public static Sprite Glow => GetSpriteOrGenerate("glow", (x, y) => {
            float fade = Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y) * 2);
            return fade * fade;
        });
        public static Sprite Arrow => GetSpriteOrGenerate("arrow", ArrowCoverage);

        // 界面圆角底板。有图集时用面板大图，没有就用代码画的。
        public static Sprite Panel
        {
            get
            {
                if (useSprites)
                {
                    Sprite cut = UiSprites.Get("panels", "large");
                    if (cut != null) return cut;
                }
                return Get("panel", (x, y) => Edge(RoundedBox(x, y, .5f, .09f)), 100, Vector4.one * 25);
            }
        }

        public static void SetUseSprites(bool enabled)
        {
            useSprites = enabled;
            UiSprites.SetEnabled(enabled);
            UiPrefabs.SetEnabled(enabled);
        }

        private static Sprite GetSpriteOrGenerate(string key, Func<float, float, float> alpha, float pixelsPerUnit = Size, Vector4 border = default)
        {
            if (border == default) border = Vector4.zero;
            return Get(key, alpha, pixelsPerUnit, border);
        }

        private static Sprite Get(string key, Func<float, float, float> alpha, float pixelsPerUnit, Vector4 border)
        {
            // 退出播放模式后旧贴图会被销毁，缓存里只剩空引用，这时重新画。
            if (cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) {
                name = "SanBuQi." + key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float value = Mathf.Clamp01(alpha((x + .5f) / Size - .5f, (y + .5f) / Size - .5f));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(value * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, pixelsPerUnit, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = texture.name;
            cache[key] = sprite;
            return sprite;
        }

        // 把到边线的距离（一个单位宽）换成抗锯齿的不透明度。
        private static float Edge(float distance) => Mathf.Clamp01(.5f - distance * Size);

        private static float RoundedBox(float x, float y, float half, float radius)
        {
            float qx = Mathf.Abs(x) - (half - radius), qy = Mathf.Abs(y) - (half - radius);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0));
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
        }

        private static float ArrowCoverage(float x, float y)
        {
            int inside = 0;
            for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                    if (InsideArrow(x + ((sx + .5f) / 4 - .5f) / Size, y + ((sy + .5f) / 4 - .5f) / Size)) inside++;
            return inside / 16f;
        }

        private static bool InsideArrow(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = arrow.Length - 1; i < arrow.Length; j = i++)
            {
                Vector2 a = arrow[i], b = arrow[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
    }
}
