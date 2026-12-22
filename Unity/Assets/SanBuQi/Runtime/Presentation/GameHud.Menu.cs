using System;
using System.Collections;
using System.Collections.Generic;
using SanBuQi.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private static Color Floor = new Color(.16f, .27f, .31f);
        private static Color FloorDeep = new Color(.10f, .18f, .215f);
        private static readonly Color LightTint = new Color(1f, .82f, .45f);
        private static readonly Color Gold = new Color(1f, .85f, .59f);
        private static readonly Vector2 Center = Vector2.one * .5f;
        private Image menuPieceBody, menuPieceGlow;
        private RectTransform samplePawn;
        private Image sampleLight;
        private TextMeshProUGUI sampleText;
        private Image sampleUp, sampleRight, sampleRing;
        private TextMeshProUGUI sampleBonus;
        private readonly RectTransform[] sampleArrows = new RectTransform[3];

        private Image Art(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Sprite sprite, Color color)
        {
            var image = Icon(parent, anchor, x, y, width, height, sprite, color);
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        private void Landscape(float shade)
        {
            var landscape = MoonArt.Picture("Night.jpg");
            var bg = Box(canvasRoot, Center, 0, 0, 1600, 900, Color.white, false);
            bg.transform.SetAsFirstSibling();
            bg.raycastTarget = false;
            if (landscape != null)
            {
                bg.sprite = landscape;
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = 16f / 9f;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            else
            {
                bg.sprite = Shapes.Block;
                bg.material = StarSky.UiMaterial;
                Stretch(bg.rectTransform);
            }
            if (shade <= 0) return;
            var curtain = Box(canvasRoot, Center, 0, 0, 0, 0, new Color(Night.r, Night.g, Night.b, shade), false);
            Stretch(curtain.rectTransform);
            curtain.transform.SetSiblingIndex(1);
            curtain.raycastTarget = false;
        }

        public void Menu(int best, Action start, Action resume, Action replay, string replayLine, Action ranks, Action settings, Action help,
            Action quit, Action tutorial = null, Action appearance = null, PieceAppearance pieceAppearance = PieceAppearance.Default)
        {
            menuActive = true;
            SetNavigation(true);
            Landscape(0);
            const float x = 98, width = 438;
            var title = MoonArt.Picture("Title.png");
            if (title != null)
                Art(root, TopLeft, x - 8, 68, 424, 149, title, Color.white);
            else Label(root, TopLeft, x, 64, width, 145, UiText.Get("game.title"), 92, Gold, TextAlignmentOptions.Left);
            Label(root, TopLeft, x, 230, width + 20, 36, "穿过棋盘，收集光点。", Body, Ink, TextAlignmentOptions.Left);
            Art(root, TopLeft, x, 280, 24, 24, MoonArt.Symbol(Glyph.Cup), Gold);
            Label(root, TopLeft, x + 36, 274, width - 36, 34, UiText.Format("menu.best", best), Caption, Gold, TextAlignmentOptions.Left);
            float y = 339;
            int count = (resume == null ? 0 : 1) + (replay == null ? 0 : 1) + (tutorial == null ? 0 : 1) +
                (ranks == null ? 0 : 1) + (appearance == null ? 0 : 1);
            float step = count >= 5 ? 62 : count == 4 ? 72 : 82;
            Button Entry(string key, Glyph icon, Action action, bool primary = false)
            {
                float h = primary ? 74 : step - 12;
                var button = AddButton(root, TopLeft, x, y, width, h, UiText.Get(key), action, primary);
                var rect = (RectTransform)button.transform;
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.margin = new Vector4(82, 0, 32, 0);
                UseSize(label, primary ? 30 : Body);
                var tint = primary ? Night : Gold;
                Art(rect, TopLeft, 29, (h - 28) / 2, 28, 28, MoonArt.Symbol(icon), tint);
                Art(rect, TopLeft, width - 51, (h - 22) / 2, 22, 22, MoonArt.Symbol(Glyph.Next), primary ? Night : Dim);
                y += primary ? 92 : step;
                return button;
            }
            var first = Entry(resume == null ? "menu.start" : "menu.continue", Glyph.Play, resume ?? start, true);
            menuDefault = first.gameObject;
            first.Select();
            if (resume != null) Entry("menu.start", Glyph.Play, start);
            if (tutorial != null) Entry("tutorial.menu", Glyph.Book, tutorial);
            if (ranks != null) Entry("menu.ranks", Glyph.Cup, ranks);
            if (appearance != null) Entry("menu.appearance", Glyph.Gem, appearance);
            if (replay != null) Entry("menu.replay", Glyph.Replay, replay);

            void Utility(int i, string key, Glyph icon, Action action)
            {
                Button button = AddButton(root, TopLeft, x + i * 150, 760, 138, 52, UiText.Get(key), action, false);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.margin = new Vector4(31, 0, 0, 0);
                UseSize(label, Caption);
                Art((RectTransform)button.transform, TopLeft, 24, 15, 22, 22, MoonArt.Symbol(icon), Dim);
            }
            Utility(0, "menu.settings", Glyph.Settings, settings);
            Utility(1, "menu.help", Glyph.Help, help);
            Utility(2, "menu.quit", Glyph.Quit, quit);
            Label(root, TopLeft, x, 833, 484, 30, UiText.Get("menu.controls"), 18, Dim, TextAlignmentOptions.Left);

            menuStage = Place(new GameObject("MoonBoard",typeof(RectTransform)).GetComponent<RectTransform>(), root, TopLeft, 562, 311, 800, 540);
            Motion.CenterPivot(menuStage);
            menuStage.localScale = Vector3.one * .96f;
            BuildStage(pieceAppearance);
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        public void SetMenuPiece(PieceAppearance appearance)
        {
            if (menuPieceBody == null) return;
            var look = PieceLooks.Resolve(appearance);
            menuPieceBody.sprite = look.Sprite;
            menuPieceBody.color = look.Tint;
            var tint = PieceLooks.Accent(appearance);
            menuPieceGlow.color = new Color(tint.r, tint.g, tint.b, .76f);
            menuPieceBody.rectTransform.sizeDelta = Vector2.one * (PieceLooks.Tier(appearance) > 0 ? 62 : 51);
        }

        // 绘景采用 7×7 斜投影。棋子、光点和两步轨迹在独立图层上更新。
        private static Vector2 Tile(int x, int y) => new Vector2(400 + (x - y) * 49, -230 - (x + y - 6) * 26);
        private void BuildStage(PieceAppearance appearance)
        {
            Art(menuStage, TopLeft, 0, 0, 800, 540, MoonArt.Picture("Board.png"), Color.white);
            var cells = new[] { Tile(1,1), Tile(5,1), Tile(0,4), Tile(2,6), Tile(6,3), Tile(3,3) };
            for (int i = 0; i < cells.Length; i++)
            {
                Vector2 cell = cells[i];
                var anchor = Place(new GameObject("Light", typeof(RectTransform)).GetComponent<RectTransform>(),
                    menuStage, TopLeft, cell.x, -cell.y, 0, 0);
                var glow = Art(anchor, Center, 0, 8, 110, 94, Shapes.Glow, Gold);
                menuPulses.Add(glow);
                menuPhases.Add(i * .9f);
                Art(anchor, Center, 0, 8, 32, 32, Shapes.Glow, Amber);
                Art(anchor, Center, 0, 8, 15, 15, Shapes.Disc, LightTint);
                var body = Art(anchor, Center, 0, 9, 9, 9, Shapes.Disc, Color.white);
                if (i == 5) sampleLight = body;
            }
            Image Arrow(Vector2 at, float angle, Color tint)
            {
                var a = Art(menuStage, TopLeft, at.x - 16, -at.y - 16, 32, 32, Shapes.Arrow, tint);
                Motion.CenterPivot(a.rectTransform);
                a.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                return a;
            }
            sampleUp = Arrow((Tile(2,4) + Tile(2,3)) * .5f, -62, Accent);
            sampleRight = Arrow((Tile(2,3) + Tile(3,3)) * .5f, -118, Amber);
            samplePawn = Place(new GameObject("Piece", typeof(RectTransform)).GetComponent<RectTransform>(), menuStage, TopLeft, 0, 0, 0, 0);
            Art(samplePawn, Center, 0, -3, 97, 40, Shapes.Glow, Color.black);
            menuPieceGlow = Art(samplePawn, Center, 0, 19, 122, 104, Shapes.Glow, new Color(.35f,1,.81f,.5f));
            menuPieceBody = Art(samplePawn, Center, 0, 20, 51, 51, Shapes.Disc, Ink);
            menuPieceBody.preserveAspect = true;
            SetMenuPiece(appearance);
            sampleRing = Art(samplePawn, Center, 0, 20, 70, 70, Shapes.Ring, Gold);
            sampleBonus = Label(samplePawn, Center, 0, 64, 116, 55, "+1", 33, Gold, TextAlignmentOptions.Center);
            var strip = Panel(root, TopLeft, 660, 795, 604, 76);
            for (int i=0; i<3; i++)
            {
                var chip = Box(strip, TopLeft, 16 + i * 54, 15, 46, 46, i == 0 ? Gold : Surface, true);
                var arrow = Art(chip.rectTransform, Center, 0, 0, 25, 25, Shapes.Arrow, i == 0 ? Night : Dim);
                sampleArrows[i] = arrow.rectTransform;
            }
            sampleText = Label(strip, TopLeft, 196, 0, 404, 76, "", Caption, Ink, TextAlignmentOptions.Left);
            AnimateSample();
        }

        private int samplePhase = -1;
        private float sampleClock;
        private void AnimateSample()
        {
            sampleClock = (sampleClock + Mathf.Min(Time.unscaledDeltaTime, .08f)) % 6.4f;
            float t = sampleClock;
            int phase = t < 1.8f ? 0 : t < 3.29f ? 1 : 2;
            if (samplePhase != phase)
            {
                samplePhase = phase;
                // 向上转弯后，移去已触发的右箭头，队尾新增向下的推力。
                for (int i = 0; i < sampleArrows.Length; i++)
                    sampleArrows[i].localRotation = Quaternion.Euler(0, 0, (i - (phase == 2 ? 0 : 1)) * 90);
                sampleText.text = phase == 0 ? "队列已满，亮箭头指向右侧" :
                    phase == 1 ? "向上转弯，先走一格" : "再向右推一格，吃到光点";
            }
            float up = Motion.Ease((t - 1.8f) / .53f);
            float push = Motion.Ease((t - 2.9f) / .48f);
            samplePawn.anchoredPosition = Vector2.Lerp(Tile(2, 4), Tile(2, 3), up) + (Tile(3, 3) - Tile(2, 3)) * push;
            samplePawn.localScale = Vector3.one * (1 - Motion.Ease((t - 5.92f) / .45f)) * Motion.Ease(t / .33f);
            float reward = Mathf.Clamp01((t - 3.29f) / 1.1f);
            sampleRing.enabled = sampleBonus.enabled = reward > 0 && reward < 1;
            if (sampleBonus.enabled)
            {
                sampleBonus.rectTransform.anchoredPosition = new Vector2(0, 60 + 52 * Motion.Ease(reward));
                sampleBonus.alpha = 1 - Motion.Ease((reward - .52f) / .48f);
                sampleRing.rectTransform.localScale = Vector3.one * (.7f + Motion.Ease(reward * 2));
                sampleRing.color = new Color(1, .87f, .58f, .85f * (1 - Motion.Ease(reward * 2)));
            }
            sampleLight.transform.parent.gameObject.SetActive(t < 3.29f);
            sampleUp.enabled = t < 1.95f;
            sampleRight.enabled = t < 3.05f;
        }

        private static Sprite verticalShade;
        private static Sprite tileShade;

        private static Sprite VerticalShade()
        {
            if (verticalShade != null) return verticalShade;
            const int width = 8, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.VerticalShade",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                float lit = Mathf.Lerp(.58f, 1f, t * t);
                byte value = (byte)Mathf.RoundToInt(lit * 255f);
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            verticalShade = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100);
            verticalShade.name = texture.name;
            return verticalShade;
        }

        // 格子只在顶上留一层浅光，深浅两色的方向一致。
        private static Sprite TileShade()
        {
            if (tileShade != null) return tileShade;
            const int width = 8, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.TileShade",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                float lit = Mathf.Lerp(.9f, 1f, t);
                byte value = (byte)Mathf.RoundToInt(lit * 255f);
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            tileShade = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100);
            tileShade.name = texture.name;
            return tileShade;
        }

        private Image Icon(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Sprite sprite, Color color)
        {
            Image image = Box(parent, anchor, x, y, width, height, color, false);
            image.sprite = sprite;
            return image;
        }
    }

    // 深色星空。渐变留在屏幕上，星星分两层慢慢错开移动。
    static class StarSky
    {
        private static Material ui;
        private static Material world;
        private static Texture2D stars;
        private static Mesh quad;

        public static Material UiMaterial => Material(ref ui, true);
        private static Material WorldMaterial => Material(ref world, false);

        public static void Fit(Camera camera)
        {
            if (camera == null) return;
            Sprite landscape = MoonArt.Picture("Night.jpg");
            if (landscape != null)
            {
                var layer = camera.transform.Find("Moonlit");
                if (layer == null)
                {
                    layer = new GameObject("Moonlit", typeof(SpriteRenderer)).transform;
                    layer.SetParent(camera.transform, false);
                    var image = layer.GetComponent<SpriteRenderer>();
                    image.sprite = landscape;
                    image.sortingOrder = -100;
                    image.color = new Color(.20f, .25f, .32f);
                    layer.localPosition = Vector3.forward * 40;
                }
                Vector3 size = landscape.bounds.size;
                layer.localScale = Vector3.one * (2 * camera.orthographicSize * Mathf.Max(1f / size.y, camera.aspect / size.x));
                return;
            }
            if (WorldMaterial == null) return;
            Transform sky = camera.transform.Find("StarSky");
            if (sky == null)
            {
                var quadObject = new GameObject("StarSky", typeof(MeshFilter), typeof(MeshRenderer));
                quadObject.GetComponent<MeshFilter>().sharedMesh = SkyQuad();
                sky = quadObject.transform;
                sky.SetParent(camera.transform, false);
                MeshRenderer renderer = quadObject.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = WorldMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            sky.localRotation = Quaternion.identity;
            sky.localPosition = new Vector3(0f, 0f, 40f);
            float height = camera.orthographicSize * 2.4f;
            float width = height * Mathf.Max(camera.aspect, .01f);
            sky.localScale = new Vector3(width, height, 1f);
        }

        private static Mesh SkyQuad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "SanBuQi.StarQuad" };
            quad.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f),
                new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f)
            };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return quad;
        }

        private static Material Material(ref Material slot, bool overlay)
        {
            if (slot != null) return slot;
            string resource = overlay ? "Shaders/StarSkyUI" : "Shaders/StarSky";
            string named = overlay ? "SanBuQi/StarSkyUI" : "SanBuQi/StarSky";
            Shader shader = Resources.Load<Shader>(resource);
            if (shader == null) shader = Shader.Find(named);
            if (shader == null) return null;
            slot = new Material(shader) { name = "SanBuQi.StarSky" };
            slot.SetTexture("_Stars", Stars());
            return slot;
        }

        private static Texture2D Stars()
        {
            if (stars != null) return stars;
            const int size = 256;
            stars = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.Stars",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
            var random = new System.Random(41);
            for (int i = 0; i < 180; i++)
            {
                int x = random.Next(size);
                int y = random.Next(size);
                byte bright = (byte)random.Next(i % 11 == 0 ? 200 : 90, 255);
                Stamp(pixels, size, x, y, bright);
                if (i % 11 != 0) continue;
                Stamp(pixels, size, x + 1, y, (byte)(bright / 3));
                Stamp(pixels, size, x - 1, y, (byte)(bright / 3));
                Stamp(pixels, size, x, y + 1, (byte)(bright / 3));
                Stamp(pixels, size, x, y - 1, (byte)(bright / 3));
            }
            stars.SetPixels32(pixels);
            stars.Apply(false, false);
            return stars;
        }

        private static void Stamp(Color32[] pixels, int size, int x, int y, byte bright)
        {
            x = (x % size + size) % size;
            y = (y % size + size) % size;
            pixels[y * size + x] = new Color32(bright, bright, (byte)Mathf.Min(255, bright + 18), 255);
        }
    }
}
