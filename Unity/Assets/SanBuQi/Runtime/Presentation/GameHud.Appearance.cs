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
            (PieceAppearance.Default, "appearance.default"),
            (PieceAppearance.Jade, "appearance.jade"),
            (PieceAppearance.Chalcedony, "appearance.chalcedony"),
            (PieceAppearance.Amethyst, "appearance.amethyst")
        };

        private RectTransform appearancePage;
        private GameObject appearanceReturnFocus;

        public bool AppearanceOpen => appearancePage != null;

        public void OpenAppearance(PieceAppearance equipped, Func<PieceAppearance, bool> equip, Action back, WeeklyBoard weekly = null)
        {
            if (AppearanceOpen) return;
            appearanceReturnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            root.gameObject.SetActive(false);
            appearancePage = new GameObject("Appearance", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(appearancePage, canvasRoot, Vector2.one * .5f, 0, 0, 1440, 900);

            Art(appearancePage, TopLeft, 84, 88, 44, 44, MoonArt.Symbol(Glyph.Gem), Gold);
            Label(appearancePage, TopLeft, 148, 70, 500, 68, UiText.Get("menu.appearance"), Display,
                Ink, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
            if (weekly != null)
            {
                Label(appearancePage, TopRight, -84, 44, 840, 38, $"周榜棋印  {weekly.balance}", Title, Amber, TextAlignmentOptions.Right);
                Label(appearancePage, TopRight, -84, 90, 860, 62, weekly.Summary(true), Caption, Dim, TextAlignmentOptions.Right);
            }
            Divider(appearancePage, 84, 160, 1272);

            RectTransform showcase = Panel(appearancePage, TopLeft, 458, 196, 898, 508);
            TextMeshProUGUI name = Label(showcase, TopLeft, 32, 24, 750, 56, "", Headline, Ink, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            TextMeshProUGUI description = Label(showcase, TopLeft, 33, 84, 750, 30, "", Body, Dim, TextAlignmentOptions.Left);
            Box(showcase, TopLeft, 502, 144, 2, 325, Color.Lerp(Surface, Ink, .24f), false).raycastTarget = false;

            Image display = Icon(showcase, TopLeft, 32, 144, 438, 325, VerticalShade(), Color.Lerp(Night, Surface, .35f));
            display.raycastTarget = false;
            Vector2 middle = Vector2.one * .5f;
            AppearanceIcon(display.rectTransform, middle, 0, -110, 245, 58, Shapes.Glow, new Color(0, 0, 0, .55f));
            Image largeGlow = AppearanceIcon(display.rectTransform, middle, 0, 0, 440, 396, Shapes.Glow, new Color(.55f, .91f, .81f, .50f));
            var orbit = Art(display.rectTransform, middle, 0, 0, 324, 324, MoonArt.Picture("Orbit.png"), Color.white);
            Image hero = AppearanceIcon(display.rectTransform, middle, 0, 0, 208, 208, Shapes.Disc, Ink);

            Label(showcase, TopLeft, 530, 143, 330, 32, UiText.Get("appearance.board"), Body, Ink, TextAlignmentOptions.Left);
            Image darkPiece = BuildAppearanceBoard(showcase, 202, MapLook.For("map-04"));
            Image lightPiece = BuildAppearanceBoard(showcase, 351, MapLook.For("hard-segmented"));
            Image[] previews = { hero, darkPiece, lightPiece };
            StartCoroutine(TurnOrbit(orbit));

            Button backButton = AddButton(appearancePage, TopLeft, 84, 751, 258, 58, UiText.Get("menu.main"), back, false);
            var veil = Box(appearancePage, Center, 0, 0, 0, 0, new Color(.018f, .045f, .085f, .82f), false);
            Stretch(veil.rectTransform);
            veil.rectTransform.sizeDelta = new Vector2(4800, 3000);
            veil.transform.SetAsFirstSibling();
            veil.raycastTarget = false;
            Label(appearancePage, TopLeft, 84, 827, 650, 29, UiText.Get("menu.controls"), Caption, Dim, TextAlignmentOptions.Left);

            int preview = Array.FindIndex(AppearanceOptions, item => item.Appearance == equipped);
            if (preview < 0) preview = 0;
            var choices = new Button[AppearanceOptions.Length];
            var states = new TextMeshProUGUI[choices.Length];
            var markers = new Image[choices.Length];
            Button apply = AddButton(appearancePage, TopRight, -84, 751, 258, 58, "", null, true);
            var applyText = apply.GetComponentInChildren<TextMeshProUGUI>();
            UseSize(applyText, Title - 4);
            apply.onClick.AddListener(() =>
            {
                PieceAppearance chosen = AppearanceOptions[preview].Appearance;
                if (chosen == equipped || !equip(chosen)) return;
                equipped = chosen;
                Refresh();
                choices[preview].Select();
            });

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
                Button choice = AddButton(appearancePage, TopLeft, 84, 196 + 128 * i, 340, 110, UiText.Get(option.Key), ShowPiece, false);
                choice.GetComponent<ButtonSpring>().SetFocusAction(ShowPiece);
                choices[index] = choice;
                var buttonRect = (RectTransform)choice.transform;
                var text = choice.GetComponentInChildren<TextMeshProUGUI>();
                Place(text.rectTransform, buttonRect, TopLeft, 104, 19, 210, 42);
                text.alignment = TextAlignmentOptions.Left;
                UseSize(text, Title - 6);

                Image tile = Icon(buttonRect, TopLeft, 15, 17, 76, 76, TileShade(), FloorDeep);
                tile.raycastTarget = false;
                var look = PieceLooks.Resolve(option.Appearance);
                AppearanceIcon(tile.rectTransform, middle, 0, option.Appearance == PieceAppearance.Chalcedony ? 2 : 0,
                    60, 60, look.Sprite, look.Tint);
                states[index] = Label(buttonRect, TopLeft, 105, 65, 164, 25, "", Caption, Accent, TextAlignmentOptions.Left);
                markers[index] = Box(buttonRect, TopRight, -10, 21, 4, 68, Accent, false);
                markers[index].raycastTarget = false;
            }

            void Refresh()
            {
                var option = AppearanceOptions[preview];
                var look = PieceLooks.Resolve(option.Appearance);
                name.text = UiText.Get(option.Key);
                description.text = UiText.Get(option.Key + ".detail");
                foreach (Image sample in previews)
                {
                    sample.sprite = look.Sprite;
                    sample.color = look.Tint;
                }
                hero.rectTransform.anchoredPosition = new Vector2(0, option.Appearance == PieceAppearance.Chalcedony ? 8 : 0);
                largeGlow.color = option.Appearance switch
                {
                    PieceAppearance.Jade => new Color(.53f,.95f,.57f,.75f),
                    PieceAppearance.Amethyst => new Color(.87f,.48f,1,.85f),
                    PieceAppearance.Chalcedony => new Color(1,.81f,.57f,.76f),
                    _ => new Color(.41f,1,.81f,.74f)
                };
                name.color = Color.Lerp(Ink, largeGlow.color, .40f);
                name.alpha = 1;

                bool usingPreview = equipped == option.Appearance;
                applyText.text = UiText.Get(usingPreview ? "appearance.selected" : "appearance.apply");
                applyText.color = usingPreview ? Dim : Night;
                apply.interactable = !usingPreview;
                for (int i = 0; i < choices.Length; i++)
                {
                    bool active = i == preview;
                    Color color = active ? Color.Lerp(Surface, Accent, .24f) : Color.Lerp(Night, Surface, .7f);
                    Tint(choices[i], color);
                    choices[i].targetGraphic.CrossFadeColor(color, 0f, true, true);
                    markers[i].gameObject.SetActive(active);
                    states[i].text = AppearanceOptions[i].Appearance == equipped ? UiText.Get("appearance.selected") : active ? "预览中" : "";
                    var choiceText = choices[i].GetComponentInChildren<TextMeshProUGUI>();
                    choiceText.rectTransform.anchoredPosition = new Vector2(104, string.IsNullOrEmpty(states[i].text) ? -34 : -19);
                    choices[i].navigation = new Navigation {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = i > 0 ? choices[i - 1] : null,
                        selectOnDown = i + 1 < choices.Length ? choices[i + 1] : backButton,
                        selectOnRight = usingPreview ? backButton : apply
                    };
                }
                apply.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = choices[preview], selectOnUp = choices[preview] };
                backButton.navigation = new Navigation {
                    mode = Navigation.Mode.Explicit, selectOnUp = choices[preview], selectOnRight = usingPreview ? choices[preview] : apply
                };
            }

            Refresh();
            SetNavigation(true);
            choices[preview].Select();
            noticePlate.transform.SetAsLastSibling();
        }

        private System.Collections.IEnumerator TurnOrbit(Image ornament)
        {
            while (ornament != null && ornament.gameObject.activeInHierarchy)
            {
                ornament.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 3);
                yield return null;
            }
        }

        public void CloseAppearance()
        {
            if (!AppearanceOpen) return;
            appearancePage.gameObject.SetActive(false);
            Destroy(appearancePage.gameObject);
            appearancePage = null;
            root.gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(appearanceReturnFocus != null ? appearanceReturnFocus : menuDefault);
            appearanceReturnFocus = null;
        }

        private Image BuildAppearanceBoard(RectTransform parent, float top, RoomColors colors)
        {
            const int columns = 8, rows = 3;
            const float tileSize = 34f, stride = 37f;
            RectTransform board = Panel(parent, TopLeft, 530, top, 330, 118);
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
            return AppearanceIcon(board, TopLeft, x + 2 * stride + 4, y + stride + 4, 26, 26, Shapes.Disc, Ink);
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
