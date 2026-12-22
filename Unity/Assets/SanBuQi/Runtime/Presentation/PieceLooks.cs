using SanBuQi.Application;
using UnityEngine;

namespace SanBuQi.Presentation
{
    internal static class PieceLooks
    {
        internal static readonly Color DefaultColor = new Color(.65f, .95f, .88f);

        private static readonly Sprite[] textures = new Sprite[7];
        private static readonly Sprite[] crests = new Sprite[7];
        private static readonly Sprite[] bezels = new Sprite[4];

        internal static int Tier(PieceAppearance piece) => piece switch
        {
            PieceAppearance.Frost => 1,
            PieceAppearance.Phoenix => 2,
            PieceAppearance.MoonDragon => 3,
            _ => 0
        };

        internal static float BoardDiameter(PieceAppearance piece) => Tier(piece) > 0 ? 1.51f : 1.19f;

        internal static Color BoardRim(PieceAppearance piece) => Tier(piece) > 0
            ? Color.Lerp(Accent(piece), Color.white, .48f) : new Color(.97f, 1f, .87f, .91f);

        // 两道切面反向受光，让棋子的金属边在不同底色上都能辨认。
        internal static Sprite Bezel(PieceAppearance piece)
        {
            int tier = Tier(piece);
            if (tier == 0) return Shapes.FineRing;
            if (bezels[tier] != null) return bezels[tier];
            const int n = 256;
            var pixels = new Color32[n * n];
            var shade = tier == 1 ? new Color(.14f, .28f, .6f) : tier == 2
                ? new Color(.61f, .08f, .015f) : new Color(.47f, .21f, .025f);
            var metal = tier == 1 ? new Color(.66f, .91f, 1) : tier == 2
                ? new Color(1, .56f, .16f) : new Color(1, .79f, .29f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n - .5f, v = (y + .5f) / n - .5f;
                float r = Mathf.Sqrt(u*u + v*v);
                if (r < .417f || r > .482f) continue;
                float a = Mathf.Atan2(v, u);
                float reflection = Mathf.Cos(2 * a + 1.18f) * .47f + Mathf.Sin(7 * a) * .21f;
                float light = r < .436f ? .68f : r < .456f ? 1 - reflection : r < .463f ? .19f : 1 + reflection;
                if (r > .475f) light = 1.48f;
                Color c = light > 1 ? Color.Lerp(metal, Color.white, (light - 1) * 1.56f) : Color.Lerp(shade, metal, light);
                pixels[y * n + x] = c;
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true)
            {
                name = "Bezel." + piece, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return bezels[tier] = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, n, 0, SpriteMeshType.FullRect);
        }

        internal static string Grade(PieceAppearance piece) => Tier(piece) switch
        {
            1 => "稀有",
            2 => "史诗",
            3 => "传说",
            _ => "基础"
        };

        internal static Color Accent(PieceAppearance piece) => piece switch
        {
            PieceAppearance.Frost => new Color(.39f, .79f, 1f),
            PieceAppearance.Phoenix => new Color(1f, .39f, .22f),
            PieceAppearance.MoonDragon => new Color(1f, .78f, .34f),
            PieceAppearance.Jade => new Color(.53f, .95f, .57f),
            PieceAppearance.Amethyst => new Color(.87f, .48f, 1f),
            PieceAppearance.Chalcedony => new Color(1f, .81f, .57f),
            _ => DefaultColor
        };

        // 主画面按需加载单枚高清原画。旧版素材包仍可从三联图集取图。
        private static Sprite Relic(PieceAppearance piece, bool compact)
        {
            int index = (int)piece;
            var cache = compact ? crests : textures;
            if (cache[index] != null) return cache[index];
            Sprite source = compact ? null : MoonArt.Picture("Relic-" + piece + ".png");
            bool single = source != null && source.texture.width == source.texture.height;
            if (!single) source = MoonArt.Picture(compact ? "BoardCrests.png" : "Relics.png");
            if (source == null) return null;
            Texture2D texture = source.texture;
            int side = texture.height;
            if (!single && texture.width != side * 3) return null;
            texture.mipMapBias = compact ? -.55f : -.27f;
            var rect = new Rect(single ? 0 : (Tier(piece) - 1) * side, 0, side, side);
            var sprite = Sprite.Create(texture, rect, Vector2.one * .5f, side, 0, SpriteMeshType.FullRect);
            sprite.name = piece.ToString();
            return cache[index] = sprite;
        }

        internal static (Sprite Sprite, Color Tint, bool Textured) Resolve(PieceAppearance appearance, bool compact = false)
        {
            if (Tier(appearance) > 0)
            {
                var relic = Relic(appearance, compact);
                if (relic == null) relic = Relic(appearance, !compact);
                return relic != null ? (relic, Color.white, true) : (Shapes.Disc, Accent(appearance), false);
            }
            string name = appearance switch
            {
                PieceAppearance.Jade => "Jade",
                PieceAppearance.Chalcedony => "Chalcedony",
                PieceAppearance.Amethyst => "Amethyst",
                _ => null
            };
            if (name == null)
            {
                var jade = MoonArt.Picture("Jade.png");
                return jade != null ? (jade, Color.white, true) : (Shapes.Disc, DefaultColor, false);
            }

            int index = (int)appearance;
            Sprite sprite = textures[index];
            if (sprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>("Pieces/" + name);
                if (sprites.Length == 1) textures[index] = sprite = sprites[0];
            }
            return sprite != null ? (sprite, Color.white, true) : (Shapes.Disc, DefaultColor, false);
        }
    }
}
