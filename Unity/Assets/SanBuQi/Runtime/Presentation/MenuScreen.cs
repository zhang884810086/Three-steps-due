using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private static Color Floor = new Color(.16f, .27f, .31f);
        private static Color FloorDeep = new Color(.10f, .18f, .215f);
        private static readonly Color PlayerTint = new Color(.65f, .95f, .88f);
        private static readonly Color LightTint = new Color(1f, .80f, .38f);

        private void BuildTitleScreen(int best, Action start, Action resume, Action replay, Action settings, Action help, Action quit)
        {
            menuActive = true;
            SetNavigation(true);
            Image backdrop = Box(canvasRoot, TopLeft, 0, 0, 0, 0, Night, false);
            Stretch(backdrop.rectTransform);
            backdrop.transform.SetAsFirstSibling();
            backdrop.raycastTarget = false;
            SoftGlow(new Vector2(.28f, .52f), 1080, new Color(Accent.r, Accent.g, Accent.b, .14f));
            SoftGlow(new Vector2(.76f, .28f), 720, new Color(Amber.r, Amber.g, Amber.b, .06f));

            menuStage = new GameObject("MenuStage", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(menuStage, root, TopLeft, 92, 112, 660, 668);
            menuStageRest = menuStage.anchoredPosition;
            BuildStage(menuStage);

            const float edge = 100, width = 460;
            TextMeshProUGUI title = Label(root, TopRight, -edge, 118, width, 108, UiText.Get("game.title"),
                78, Ink, TextAlignmentOptions.Left);
            title.characterSpacing = 7;
            title.fontStyle = FontStyles.Bold;
            Label(root, TopRight, -edge, 240, width, 88, UiText.Get("menu.intro"), 21, Ink, TextAlignmentOptions.TopLeft);
            Divider(root, 1440 - edge - width, 342, width);
            Label(root, TopRight, -edge, 356, width, 34, UiText.Format("menu.best", best), Body + 2, Amber, TextAlignmentOptions.Left);

            float y = 423;
            Button first = AddButton(root, TopRight, -edge, y, width, 66,
                UiText.Get(resume != null ? "menu.continue" : "menu.start"), resume ?? start, true);
            first.GetComponentInChildren<TextMeshProUGUI>().fontSize = Title;
            menuDefault = first.gameObject;
            first.Select();
            y += 80;
            if (resume != null) y = MenuButton(edge, y, width, 50, UiText.Get("menu.start"), start, false);
            if (replay != null) y = MenuButton(edge, y, width, 50, UiText.Get("menu.replay"), replay, false);
            float half = (width - SpSm) * .5f;
            MenuButton(edge + half + SpSm, y, half, 48, UiText.Get("menu.help"), help, false);
            y = MenuButton(edge, y, half, 48, UiText.Get("menu.settings"), settings, false);
            MenuButton(edge, y, width, 44, UiText.Get("menu.quit"), quit, false);

            Divider(root, 92, 820, 1248);
            Label(root, TopLeft, 92, 830, 900, 32, UiText.Get("menu.controls"), Body, Dim, TextAlignmentOptions.Left);
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private void BuildStage(RectTransform stage)
        {
            RectTransform plate = Panel(stage, TopLeft, 0, 0, 660, 668);
            plate.GetComponent<Image>().raycastTarget = false;
            Label(stage, TopLeft, 32, 19, 150, 30, UiText.Get("menu.board"), Body + 2, Ink, TextAlignmentOptions.Left);
            Legend(stage, 275, Shapes.Disc, PlayerTint, UiText.Get("menu.player"));
            Legend(stage, 385, Shapes.Disc, LightTint, UiText.Get("menu.light"));
            Legend(stage, 495, Shapes.Frame, Accent, UiText.Get("menu.corner"));
            Divider(stage, 32, 62, 596);
            bool reveal = UnityEngine.Random.value < .5f;
            var bits = new List<MapBit>();
            string[] rows = {
                "  ######  ",
                " ######## ",
                "####L#####",
                "## P##L ##",
                "##### C###",
                " ######## ",
                "  ######  "
            };
            const float cell = 54f;
            const float gap = 7f;
            float span = rows[0].Length * cell + (rows[0].Length - 1) * gap;
            float originX = (660f - span) * .5f;
            float originY = 86f;

            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char kind = rows[y][x];
                    if (kind == ' ') continue;
                    float left = originX + x * (cell + gap);
                    float top = originY + y * (cell + gap);
                    bool deep = (x + y) % 2 == 0;
                    Image tile = Icon(stage, TopLeft, left, top, cell, cell, Shapes.Tile, deep ? FloorDeep : Floor);
                    tile.raycastTarget = false;
                    Track(bits, tile, x, y, reveal, rows.Length);
                    if (kind == 'P') Marker(stage, left, top, cell, PlayerTint, true, bits, x, y, reveal, rows.Length);
                    else if (kind == 'L') Marker(stage, left, top, cell, LightTint, false, bits, x, y, reveal, rows.Length);
                    else if (kind == 'C')
                    {
                        Image corner = Icon(stage, TopLeft, left + 6, top + 6, cell - 12, cell - 12, Shapes.Frame, Accent);
                        corner.raycastTarget = false;
                        Track(bits, corner, x, y, reveal, rows.Length);
                    }
                }

            // 示例队首向右。棋子先按输入向上走，再被推向右侧的光点。
            float stride = cell + gap;
            float centerX = originX + 3 * stride + cell * .5f;
            float centerY = originY + 2 * stride + cell * .5f;
            PathArrow(stage, centerX, centerY + stride * .5f, 0f, PlayerTint, bits, reveal, rows.Length);
            PathArrow(stage, centerX + stride * .5f, centerY, -90f, Amber, bits, reveal, rows.Length);

            float gridHeight = rows.Length * cell + (rows.Length - 1) * gap;
            Image line = null;
            if (reveal)
            {
                line = Box(stage, TopLeft, originX, originY, span, 3, Amber, false);
                line.raycastTarget = false;
            }
            menuMapReady = false;
            StartCoroutine(IntroduceMenuMap(bits, reveal, line, originY, gridHeight));

            DrawDebt(stage, originX, originY + rows.Length * (cell + gap) + 22, span);
        }

        private void PathArrow(RectTransform stage, float x, float y, float angle, Color tint,
            List<MapBit> bits, bool reveal, int rows)
        {
            Image arrow = Icon(stage, TopLeft, x - 11, y - 11, 22, 22, Shapes.Arrow, tint);
            arrow.raycastTarget = false;
            Track(bits, arrow, 3, 3, reveal, rows);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void Legend(RectTransform stage, float x, Sprite sprite, Color color, string caption)
        {
            Icon(stage, TopLeft, x, 27, 16, 16, sprite, color).raycastTarget = false;
            Label(stage, TopLeft, x + 24, 19, 106, 30, caption, Body, Dim, TextAlignmentOptions.Left);
        }

        private sealed class MapBit
        {
            public RectTransform rect;
            public Vector2 home;
            public float delay;
            public float from;
            public float gate;
        }

        private void Track(List<MapBit> bits, Image image, int x, int y, bool reveal, int rows)
        {
            RectTransform rect = image.rectTransform;
            Motion.CenterPivot(rect);
            rect.localScale = Vector3.zero;
            bits.Add(new MapBit
            {
                rect = rect,
                home = rect.anchoredPosition,
                delay = (x + y) * .04f,
                from = reveal ? 0f : (x + y) % 2 == 0 ? -14f : 14f,
                gate = rows <= 1 ? 0f : y / (rows - 1f) * .72f
            });
        }

        // 交错：格子从左右滑入。揭示：一条亮线自上而下扫过。都按时间缓动，不回弹。
        private IEnumerator IntroduceMenuMap(List<MapBit> bits, bool reveal, Image line, float gridTop, float gridHeight)
        {
            yield return null;
            float start = Time.unscaledTime;
            const float duration = 1.05f;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                float sweep = Motion.Ease(elapsed / .8f);
                if (line != null)
                {
                    Vector2 position = line.rectTransform.anchoredPosition;
                    position.y = -(gridTop + sweep * gridHeight);
                    line.rectTransform.anchoredPosition = position;
                    Color color = line.color;
                    color.a = sweep < .88f ? 1f : 1f - (sweep - .88f) / .12f;
                    line.color = color;
                }
                foreach (MapBit bit in bits)
                {
                    if (bit.rect == null) continue;
                    float local = reveal
                        ? Mathf.InverseLerp(bit.gate, bit.gate + .28f, sweep)
                        : Mathf.InverseLerp(bit.delay, bit.delay + .34f, elapsed);
                    float progress = Motion.Ease(local);
                    bit.rect.anchoredPosition = bit.home + new Vector2(bit.from * (1f - progress), 0f);
                    bit.rect.localScale = new Vector3(progress, progress, 1f);
                }
                yield return null;
            }
            foreach (MapBit bit in bits)
            {
                if (bit.rect == null) continue;
                bit.rect.anchoredPosition = bit.home;
                bit.rect.localScale = Vector3.one;
            }
            if (line != null) Destroy(line.gameObject);
            menuMapReady = true;
        }

        private void Marker(RectTransform stage, float left, float top, float cell, Color color, bool player,
            List<MapBit> bits, int x, int y, bool reveal, int rows)
        {
            float pad = player ? 8f : 14f;
            Image glow = Icon(stage, TopLeft, left - 8, top - 8, cell + 16, cell + 16, Shapes.Glow, new Color(color.r, color.g, color.b, .9f));
            glow.raycastTarget = false;
            menuPulses.Add(glow);
            menuPhases.Add(menuPulses.Count * .9f);
            Track(bits, glow, x, y, reveal, rows);
            Image body = Icon(stage, TopLeft, left + pad, top + pad, cell - pad * 2, cell - pad * 2, Shapes.Disc, color);
            body.raycastTarget = false;
            Track(bits, body, x, y, reveal, rows);
        }

        private void DrawDebt(RectTransform stage, float x, float y, float width)
        {
            Image rule = Box(stage, TopLeft, x, y, width, 1, new Color(Ink.r, Ink.g, Ink.b, .14f), false);
            rule.raycastTarget = false;
            Label(stage, TopLeft, x, y + SpMd, width, Body + SpXs, UiText.Get("menu.push"), Body, Amber, TextAlignmentOptions.Left);
            float[] turns = { -90f, 0f, 90f };
            const float chip = 50f;
            float chipTop = y + 48;
            for (int i = 0; i < turns.Length; i++)
            {
                Image plate = Icon(stage, TopLeft, x + i * 60, chipTop, chip, chip, Shapes.Panel, i == 0 ? Amber : Surface);
                plate.raycastTarget = false;
                Image arrow = Icon(plate.rectTransform, Vector2.one * .5f, 0, 0, 28, 28, Shapes.Arrow, i == 0 ? Night : Ink);
                arrow.rectTransform.localEulerAngles = new Vector3(0, 0, turns[i]);
                arrow.raycastTarget = false;
            }
            Label(stage, TopLeft, x + 196, chipTop, width - 196, chip, UiText.Get("menu.pushBody"), Body, Dim, TextAlignmentOptions.MidlineLeft);
        }

        private float MenuButton(float edge, float y, float width, float height, string label, Action action, bool primary)
        {
            Button button = AddButton(root, TopRight, -edge, y, width, height, label, action, primary);
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.fontSize = primary ? Title : Body;
            text.alignment = TextAlignmentOptions.Center;
            return y + height + SpXs;
        }

        private void SoftGlow(Vector2 anchor, float size, Color color)
        {
            Image glow = Box(root, anchor, 0, 0, size, size, color, false);
            glow.sprite = Shapes.Glow;
            glow.raycastTarget = false;
            RectTransform rect = glow.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
        }

        private Image Icon(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Sprite sprite, Color color)
        {
            Image image = Box(parent, anchor, x, y, width, height, color, false);
            image.sprite = sprite;
            return image;
        }
    }
}
