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

        public void OpenAppearance(PieceAppearance equipped, Func<PieceAppearance, bool> equip, Action back)
        {
            if (AppearanceOpen) return;
            appearanceReturnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            root.gameObject.SetActive(false);
            appearancePage = new GameObject("Appearance", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(appearancePage, canvasRoot, Vector2.one * .5f, 0, 0, 1440, 900);

            Label(appearancePage, TopLeft, 84, 70, 600, 68, UiText.Get("menu.appearance"), Display,
                Ink, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
            Divider(appearancePage, 84, 160, 1272);

            RectTransform showcase = Panel(appearancePage, TopLeft, 458, 196, 898, 508);
            TextMeshProUGUI name = Label(showcase, TopLeft, 32, 24, 750, 56, "", Headline, Ink, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            TextMeshProUGUI description = Label(showcase, TopLeft, 33, 84, 750, 30, "", Body, Dim, TextAlignmentOptions.Left);
            Box(showcase, TopLeft, 502, 144, 2, 325, Color.Lerp(Surface, Ink, .24f), false).raycastTarget = false;

            Image display = Icon(showcase, TopLeft, 32, 144, 438, 325, VerticalShade(), Color.Lerp(Night, Surface, .35f));
            display.raycastTarget = false;
            Vector2 middle = Vector2.one * .5f;
            AppearanceIcon(display.rectTransform, middle, 0, -91, 245, 58, Shapes.Glow, new Color(0, 0, 0, .55f));
            Image largeGlow = AppearanceIcon(display.rectTransform, middle, 0, 0, 346, 300, Shapes.Glow, new Color(.55f, .91f, .81f, .50f));
            Image hero = AppearanceIcon(display.rectTransform, middle, 0, 0, 221, 221, Shapes.Disc, Ink);

            Label(showcase, TopLeft, 530, 143, 330, 32, UiText.Get("appearance.board"), Body, Ink, TextAlignmentOptions.Left);
            Image darkPiece = BuildAppearanceBoard(showcase, 202, MapLook.For("map-04"));
            Image lightPiece = BuildAppearanceBoard(showcase, 351, MapLook.For("hard-segmented"));
            Image[] previews = { hero, darkPiece, lightPiece };

            Button backButton = AddButton(appearancePage, TopLeft, 84, 751, 258, 58, UiText.Get("menu.main"), back, false);
            DressMenuButton(backButton, 258, 58, false, Accent);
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
                    52, 52, look.Sprite, look.Tint);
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
                largeGlow.gameObject.SetActive(!look.Textured);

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
                    states[i].text = AppearanceOptions[i].Appearance == equipped ? UiText.Get("appearance.selected") : "";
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
            return AppearanceIcon(board, TopLeft, x + 2 * stride + 7, y + stride + 7, 20, 20, Shapes.Disc, Ink);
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
