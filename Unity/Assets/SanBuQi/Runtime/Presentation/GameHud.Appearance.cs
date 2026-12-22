using System;
using SanBuQi.Application;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private static readonly (PieceAppearance Appearance, string Key)[] AppearanceOptions =
        {
            (PieceAppearance.MoonDragon, "appearance.dragon"),
            (PieceAppearance.Phoenix, "appearance.phoenix"),
            (PieceAppearance.Frost, "appearance.frost"),
            (PieceAppearance.Default, "appearance.default"),
            (PieceAppearance.Jade, "appearance.jade"),
            (PieceAppearance.Chalcedony, "appearance.chalcedony"),
            (PieceAppearance.Amethyst, "appearance.amethyst")
        };

        private RectTransform appearancePage, inspection;
        private GameObject appearanceReturnFocus;
        private Button inspectButton;
        private PieceShowcase showcaseArt, inspectedArt;
        public bool AppearanceOpen => appearancePage != null;

        private static Color RankTint(PieceAppearance piece) => PieceLooks.Tier(piece) == 0
            ? Dim : Color.Lerp(PieceLooks.Accent(piece), Color.white, .18f);

        public void OpenAppearance(PieceAppearance equipped, Func<PieceAppearance, bool> equip, Action back, WeeklyBoard weekly = null)
        {
            if (AppearanceOpen) return;
            appearanceReturnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            root.gameObject.SetActive(false);
            appearancePage = Place(new GameObject("Appearance", typeof(RectTransform)).GetComponent<RectTransform>(),
                canvasRoot, Center, 0, 0, 1440, 900);
            var veil = Box(appearancePage, Center, 0, 0, 6000, 4000, new Color(.018f, .045f, .085f, .84f), false);
            veil.raycastTarget = false;
            Art(appearancePage, TopLeft, 64, 56, 46, 46, MoonArt.Symbol(Glyph.Gem), Gold);
            Label(appearancePage, TopLeft, 130, 37, 400, 80, "棋子外观", Display, Ink, TextAlignmentOptions.Left);
            if (weekly != null)
            {
                Label(appearancePage, TopRight, -64, 27, 840, 40, $"周榜棋印  {weekly.balance}", Title, Amber, TextAlignmentOptions.Right);
                Label(appearancePage, TopRight, -64, 70, 860, 52, weekly.Summary(true), 20, Dim, TextAlignmentOptions.Right);
            }
            Divider(appearancePage, 64, 128, 1312);
            var panel = Panel(appearancePage, TopLeft, 466, 154, 910, 594);
            var name = Label(panel, TopLeft, 36, 20, 530, 66, "", Headline, Ink, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            var description = Label(panel, TopLeft, 37, 91, 822, 38, "", 23, Dim, TextAlignmentOptions.Left);
            var grade = Label(panel, TopRight, -40, 27, 86, 54, "", 28, Gold, TextAlignmentOptions.Right);
            var diamonds = new Image[4];
            for (int i = 0; i < diamonds.Length; i++)
            {
                diamonds[i] = Art(panel, TopRight, -126 - i * 23, 48, 12, 12, Shapes.Block, Gold);
                Motion.CenterPivot(diamonds[i].rectTransform);
                diamonds[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }

            Divider(panel, 36, 145, 838);
            showcaseArt = new PieceShowcase(this, panel, 260, 368, 328);
            Box(panel, TopLeft, 508, 185, 1, 364, Color.Lerp(Surface, Ink, .2f), false).raycastTarget = false;
            Label(panel, TopLeft, 544, 181, 330, 40, UiText.Get("appearance.board"), Body, Ink, TextAlignmentOptions.Left);
            var darkPiece = BuildAppearanceBoard(panel, 249, MapLook.For("map-04"));
            var lightPiece = BuildAppearanceBoard(panel, 402, MapLook.For("hard-segmented"));

            var backButton = AddButton(appearancePage, TopLeft, 64, 789, 230, 62, UiText.Get("menu.main"), back, false);
            Label(appearancePage, TopLeft, 330, 800, 470, 40, UiText.Get("menu.controls"), 20, Dim, TextAlignmentOptions.Left);
            int preview = Array.FindIndex(AppearanceOptions, item => item.Appearance == equipped);
            if (preview < 0) preview = 0;
            var choices = new Button[AppearanceOptions.Length];
            var states = new TextMeshProUGUI[choices.Length];
            var markers = new Image[choices.Length];
            var apply = AddButton(appearancePage, TopRight, -64, 789, 272, 62, "", null, true);
            var applyText = apply.GetComponentInChildren<TextMeshProUGUI>();
            UseSize(applyText, 27);
            apply.onClick.AddListener(() =>
            {
                var chosen = AppearanceOptions[preview].Appearance;
                if (chosen == equipped || !equip(chosen)) return;
                equipped = chosen;
                Refresh();
                showcaseArt.Pulse();
                choices[preview].Select();
            });
            inspectButton = AddButton(appearancePage, TopRight, -356, 789, 222, 62, "放大鉴赏", () =>
            {
                var option = AppearanceOptions[preview];
                InspectPiece(option.Appearance, UiText.Get(option.Key));
            }, false);

            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var option = AppearanceOptions[index];
                void ShowPiece()
                {
                    if (preview == index) return;
                    preview = index;
                    Refresh();
                }
                Button choice = AddButton(appearancePage, TopLeft, 64, 154 + 86 * i, 376, 78, UiText.Get(option.Key), ShowPiece, false);
                choice.GetComponent<ButtonSpring>().SetFocusAction(ShowPiece);
                choices[index] = choice;
                var rect = (RectTransform)choice.transform;
                var text = choice.GetComponentInChildren<TextMeshProUGUI>();
                Place(text.rectTransform, rect, TopLeft, 100, 19, 165, 40);
                text.alignment = TextAlignmentOptions.Left;
                UseSize(text, 25);
                Color tint = RankTint(option.Appearance);
                var look = PieceLooks.Resolve(option.Appearance, compact: true);
                Art(rect, TopLeft, 16, 1, 78, 76, Shapes.Glow, new Color(tint.r, tint.g, tint.b, .46f));
                AppearanceIcon(rect, TopLeft, 26, 10, 58, 58, look.Sprite, look.Tint);
                Label(rect, TopRight, -22, 20, 85, 38, PieceLooks.Grade(option.Appearance), 21, tint, TextAlignmentOptions.Right);
                states[i] = Label(rect, TopLeft, 101, 43, 162, 30, "", 18, Accent, TextAlignmentOptions.Left);
                markers[i] = Box(rect, TopRight, -7, 12, 3, 54, tint, false);
                markers[i].raycastTarget = false;
            }

            void Refresh()
            {
                var option = AppearanceOptions[preview];
                var piece = option.Appearance;
                var look = PieceLooks.Resolve(piece);
                name.text = UiText.Get(option.Key);
                description.text = UiText.Get(option.Key + ".detail");
                grade.text = PieceLooks.Grade(piece);
                grade.color = RankTint(piece);
                for (int i = 0; i < diamonds.Length; i++)
                    diamonds[i].color = i <= PieceLooks.Tier(piece) ? grade.color : Color.Lerp(Surface, Ink, .16f);
                name.color = Color.Lerp(Ink, PieceLooks.Accent(piece), .47f);
                showcaseArt.Show(piece);
                darkPiece.rim.sprite = lightPiece.rim.sprite = PieceLooks.Bezel(piece);
                darkPiece.rim.color = lightPiece.rim.color = PieceLooks.Tier(piece) > 0 ? Color.white : PieceLooks.BoardRim(piece);
                darkPiece.body.sprite = lightPiece.body.sprite = look.Sprite;
                darkPiece.body.color = lightPiece.body.color = look.Tint;
                darkPiece.body.rectTransform.sizeDelta = lightPiece.body.rectTransform.sizeDelta =
                    Vector2.one * (PreviewStride * PieceLooks.BoardDiameter(piece));

                bool usingPreview = equipped == piece;
                applyText.text = UiText.Get(usingPreview ? "appearance.selected" : "appearance.apply");
                applyText.color = usingPreview ? Dim : Night;
                apply.interactable = !usingPreview;
                for (int i = 0; i < choices.Length; i++)
                {
                    bool active = i == preview;
                    Color color = active ? Color.Lerp(Surface, RankTint(piece), .20f) : Color.Lerp(Night, Surface, .73f);
                    Tint(choices[i], color);
                    choices[i].targetGraphic.CrossFadeColor(color, 0f, true, true);
                    markers[i].gameObject.SetActive(active);
                    states[i].text = AppearanceOptions[i].Appearance == equipped ? UiText.Get("appearance.selected") : active ? "预览中" : "";
                    var choiceText = choices[i].GetComponentInChildren<TextMeshProUGUI>();
                    choiceText.rectTransform.anchoredPosition = new Vector2(100, string.IsNullOrEmpty(states[i].text) ? -19 : -7);
                    choices[i].navigation = new Navigation {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = i > 0 ? choices[i - 1] : null,
                        selectOnDown = i + 1 < choices.Length ? choices[i + 1] : backButton,
                        selectOnRight = usingPreview ? inspectButton : apply
                    };
                }
                apply.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = inspectButton, selectOnUp = choices[preview] };
                inspectButton.navigation = new Navigation {
                    mode = Navigation.Mode.Explicit, selectOnLeft = backButton, selectOnUp = choices[preview], selectOnRight = usingPreview ? null : apply
                };
                backButton.navigation = new Navigation {
                    mode = Navigation.Mode.Explicit, selectOnUp = choices[preview], selectOnRight = inspectButton
                };
            }

            Refresh();
            SetNavigation(true);
            choices[preview].Select();
            noticePlate.transform.SetAsLastSibling();
        }

        private void InspectPiece(PieceAppearance piece, string name)
        {
            appearancePage.gameObject.SetActive(false);
            inspection = Place(new GameObject("Inspection", typeof(RectTransform)).GetComponent<RectTransform>(),
                canvasRoot, Center, 0, 0, 1440, 900);
            var veil = Box(inspection, Center, 0, 0, 6000, 4000, new Color(.012f, .032f, .066f, .91f), false);
            veil.raycastTarget = false;
            inspectedArt = new PieceShowcase(this, inspection, 720, 432, 590);
            inspectedArt.Show(piece);
            Label(inspection, TopLeft, 65, 52, 345, 48, PieceLooks.Grade(piece), 28, RankTint(piece), TextAlignmentOptions.Left);
            Label(inspection, TopLeft, 63, 95, 340, 80, name, Display, Ink, TextAlignmentOptions.Left);
            var leave = AddButton(inspection, TopCenter, 0, 810, 298, 58, "返回外观    Esc", () => CloseInspection(), false);
            leave.Select();
        }

        public bool CloseInspection()
        {
            if (inspection == null) return false;
            inspectedArt = null;
            inspection.gameObject.SetActive(false);
            Destroy(inspection.gameObject);
            inspection = null;
            appearancePage.gameObject.SetActive(true);
            inspectButton.Select();
            return true;
        }

        public void CloseAppearance()
        {
            if (!AppearanceOpen) return;
            CloseInspection();
            showcaseArt = null;
            appearancePage.gameObject.SetActive(false);
            Destroy(appearancePage.gameObject);
            appearancePage = null;
            root.gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(appearanceReturnFocus != null ? appearanceReturnFocus : menuDefault);
            appearanceReturnFocus = null;
        }

        // 外观页和放大鉴赏共用同一套图层。更换选项时复用星点，不在每帧创建对象。
        private sealed class PieceShowcase
        {
            private readonly Image hero, aura, orbit, shine, flare;
            private readonly Image[] motes = new Image[26];
            private readonly float size;
            private float start;
            private float pulseAt = -10;
            public void Pulse() => pulseAt = Time.unscaledTime;
            public Vector2 ArtOffset(Vector2 screenPoint) => (Vector2)hero.rectTransform.InverseTransformPoint(screenPoint) / size;
            private Color tint;
            private PieceAppearance piece;

            public PieceShowcase(GameHud hud, RectTransform parent, float x, float y, float size)
            {
                this.size = size;
                var group = Place(new GameObject("Exhibit", typeof(RectTransform)).GetComponent<RectTransform>(), parent, TopLeft, x, y, 0, 0);
                Image Layer(float scale, Sprite sprite) => hud.Art(group, Center, 0, 0, size * scale, size * scale, sprite, Color.white);
                aura = Layer(1.74f, Shapes.Glow);
                orbit = Layer(1.27f, MoonArt.Picture("Orbit.png"));
                for (int i = 0; i < motes.Length; i++)
                    motes[i] = Layer(.04f, i % 3 == 0 ? Shapes.Glint : Shapes.Disc);
                hero = Layer(1, Shapes.Disc);
                hero.preserveAspect = true;
                flare = Layer(.38f, Shapes.Glow);
                shine = Layer(.18f, Shapes.Glint);
            }

            public void Show(PieceAppearance selection)
            {
                piece = selection;
                var look = PieceLooks.Resolve(piece);
                pulseAt = -10;
                hero.sprite = look.Sprite;
                hero.color = look.Tint;
                tint = PieceLooks.Accent(piece);
                start = Time.unscaledTime;
                int tier = PieceLooks.Tier(piece);
                orbit.color = tier == 1 ? new Color(.55f, .9f, 1f) : Color.white;
                flare.enabled = shine.enabled = tier > 0;
                for (int i = 0; i < motes.Length; i++)
                    motes[i].enabled = tier > 0 && i < 8 + tier * 6;
                Tick();
            }

            public void Tick()
            {
                float t = Time.unscaledTime - start;
                float wave = Mathf.Sin(t * 2);
                float progress = Mathf.Clamp01((Time.unscaledTime - pulseAt) / .64f);
                float pulse = Mathf.Sin(progress * Mathf.PI) * (1f - progress);
                float scale = .91f + .09f * Motion.Ease(t * 4) + .12f * pulse;
                int tier = PieceLooks.Tier(piece);
                hero.rectTransform.localScale = Vector3.one * scale * (tier == 0 ? .84f : 1);
                hero.rectTransform.anchoredPosition = Vector2.up * (wave * .009f + (piece == PieceAppearance.Chalcedony ? .03f : 0)) * size;
                orbit.rectTransform.localRotation = Quaternion.Euler(0, 0, t * (3 + tier * 2));
                aura.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(.68f + wave * .12f + pulse));
                if (tier == 0) return;

                // 反光只在晶面、火核或月珠上扫过，保持主体纹理清楚。
                float phase = Mathf.Repeat(t * .35f + .11f, 1);
                float flash = Mathf.Pow(Mathf.Max(0, Mathf.Sin(phase * Mathf.PI * 2)), 3);
                Vector2 focus = tier == 1 ? new Vector2(-.05f, .07f) :
                    tier == 2 ? new Vector2(-.04f, -.13f) : new Vector2(-.10f, -.015f);
                shine.rectTransform.anchoredPosition = flare.rectTransform.anchoredPosition =
                    hero.rectTransform.anchoredPosition + (focus + new Vector2(phase - .25f, .25f - phase) * .26f) * size * scale;
                shine.rectTransform.localRotation = Quaternion.Euler(0, 0, 100 * phase);
                shine.color = new Color(1, 1, 1, flash);
                flare.color = new Color(1, .98f, .86f, .51f * flash);

                for (int i = 0; i < motes.Length; i++)
                {
                    var dot = motes[i];
                    if (!dot.enabled) break;
                    float seed = i * 2.4f;
                    float u = Mathf.Repeat(i * .618f + t * (.17f + (i % 4) * .041f), 1);
                    float life = Mathf.Sin(u * Mathf.PI);
                    float side = (i % 2 == 0 ? 1 : -1) * (.43f + .24f * Mathf.Repeat(i * .381f, 1));
                    Vector2 offset;
                    if (tier == 1) // 冰屑随风下落
                        offset = new Vector2(side + .06f * Mathf.Sin(seed + u * 6), .61f - u * 1.22f);
                    else if (tier == 2) // 余烬升腾
                        offset = new Vector2(side * (.55f + .55f * life) + .04f * Mathf.Cos(seed + 11 * u), u * 1.15f - .58f);
                    else // 双层星轨
                    {
                        float angle = seed + t * (i % 2 == 0 ? .34f : -.24f);
                        offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .92f) * (.55f + i % 4 * .036f);
                    }
                    dot.rectTransform.anchoredPosition = offset * size;
                    float radius = (1 + 1.8f * pulse) * size * life * (i % 3 == 0 ? .062f : .013f);
                    dot.rectTransform.sizeDelta = new Vector2(radius, tier == 2 ? radius * 1.5f : radius);
                    Color color = Color.Lerp(tint, Color.white, (i % 3) * .34f);
                    color.a = life * .92f;
                    dot.color = color;
                }
            }
        }

        private const float PreviewStride = 37f;
        private (Image body, Image rim) BuildAppearanceBoard(RectTransform parent, float top, RoomColors colors)
        {
            const int columns = 8, rows = 3;
            const float tileSize = 34f, stride = PreviewStride;
            RectTransform board = Panel(parent, TopLeft, 544, top, 330, 118);
            board.GetComponent<Image>().raycastTarget = false;
            const float x = 18, y = 5;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    bool wall = (row == 0 && (column == 0 || column == 1 || column == 7)) || (row == 2 && column == 7);
                    Color color = wall ? colors.Wall : ((row + column) % 2 == 0 ? colors.Floor : colors.FloorDeep);
                    Image tile = Icon(board, TopLeft, x + column * stride, y + row * stride, tileSize, tileSize, TileShade(), color);
                    tile.raycastTarget = false;
                }
            }
            AppearanceIcon(board, TopLeft, x + 5 * stride + 12, y + stride + 12, 10, 10, Shapes.Disc, LightTint);
            AppearanceIcon(board, TopLeft, x + 3 * stride + 5, y + stride * 2 + 5, 24, 24, Shapes.Frame, Accent);
            var pivot = Place(new GameObject("PreviewPiece", typeof(RectTransform)).GetComponent<RectTransform>(),
                board, TopLeft, x + 2 * stride + 17, y + stride + 17, 0, 0);
            AppearanceIcon(pivot, Center, 0, 0, 63, 63, Shapes.Disc, Night);
            var rim = AppearanceIcon(pivot, Center, 0, 0, 59, 59, Shapes.FineRing, Ink);
            var body = AppearanceIcon(pivot, Center, 0, 0, 32, 32, Shapes.Disc, Ink);
            return (body, rim);
        }

        private Image AppearanceIcon(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Sprite sprite, Color tint)
        {
            Image image = Icon(parent, anchor, x, y, width, height, sprite, tint);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
