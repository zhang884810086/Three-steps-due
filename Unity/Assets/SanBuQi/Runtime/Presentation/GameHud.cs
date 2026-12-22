using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    // 两栏之间的区域为棋盘相机取景；整个布局按窗口短边约束等比缩放。
    public sealed partial class GameHud : MonoBehaviour
    {
        private const float Column = 220;
        private const float SideWidth = Column + 48;
        private static float Margin = 32;
        private const float ChipSize = 46;
        private static float ChipGap = 8;
        private const float ModalWidth = 568;
        private static int Display = 52, Headline = 42, Title = 34, Body = 24, Caption = 22;
        private static int SpXxs = 4, SpXs = 8, SpSm = 12, SpMd = 16, SpLg = 24, SpXl = 32, SpXxl = 48;
        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Vector2 TopCenter = new Vector2(.5f, 1);
        private static readonly Vector2 TopRight = new Vector2(1, 1);
        private static readonly Vector2 BottomCenter = new Vector2(.5f, 0);
        private static Color Ink = new Color(.86f, .92f, .91f);
        private static Color Dim = new Color(.47f, .58f, .60f);
        private static Color Accent = new Color(.61f, .91f, .81f);
        private static Color Amber = new Color(1f, .70f, .30f);
        private static Color Danger = new Color(.95f, .36f, .30f);
        private static Color Surface = new Color(.11f, .20f, .23f);
        private static Color Hollow = new Color(.075f, .125f, .145f);
        private static Color Night = new Color(.04f, .063f, .078f);

        private readonly Vector3[] corners = new Vector3[4];
        private Font sourceFont;
        private readonly Dictionary<int, TMP_FontAsset> bitmapFonts = new Dictionary<int, TMP_FontAsset>();
        private float textScale = -1f;
        private RectTransform canvasRoot;
        private RectTransform root;
        private CanvasGroup contentGroup;
        private RectTransform dialog;
        private CanvasGroup dialogGroup;
        private GameObject returnFocus;
        private GameObject menuDefault;
        private bool menuActive;
        private TextMeshProUGUI keysHint;
        private TextMeshProUGUI roomDetails;
        private TextMeshProUGUI queueLabel;
        private RectTransform overlay;
        private float modalY;
        private RectTransform boardArea;
        private TextMeshProUGUI notice;
        private Image noticePlate;
        private float noticeUntil;
        private Image flash;
        private TextMeshProUGUI mapName;
        private TextMeshProUGUI hungerText;
        private TextMeshProUGUI scoreText;
        private TextMeshProUGUI comboText;
        private TextMeshProUGUI bestText;
        private TextMeshProUGUI status;
        private TextMeshProUGUI settleHint;
        private TextMeshProUGUI pauseLabel;
        private TextMeshProUGUI speedLabel;
        private TextMeshProUGUI replayProgress;
        private Button replayPlayButton, replayBackButton, replayForwardButton, previousDamageButton, nextDamageButton;
        private TextMeshProUGUI replayDamageStatus;
        private Image[] hearts;
        private Image[] comboDots;
        private Image[] chips;
        private Image[] chipArrows;
        private TextMeshProUGUI secondLabel;
        private Image[] secondChips;
        private Image[] secondArrows;
        private Image hungerFill;
        private Button settleButton;
        private TextMeshProUGUI settleLabel;
        private bool replay;
        private RectTransform menuStage;
        private readonly List<Image> menuPulses = new List<Image>();
        private readonly List<float> menuPhases = new List<float>();
        private int menuCardIndex;

        public bool ModalOpen => overlay != null;

        // 留给棋盘的屏幕区域，单位是像素。
        public Rect BoardArea => boardArea == null ? Rect.zero : ScreenBounds(boardArea);

        private Rect ScreenBounds(RectTransform element)
        {
            element.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        public void Initialize()
        {
            ApplyTheme();
            sourceFont = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            if (sourceFont == null) throw new InvalidOperationException("中文字体资源缺失。");
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRoot = canvasObject.GetComponent<RectTransform>();
            root = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(root, canvasRoot, Vector2.one * .5f, 0, 0, 1440, 900);
            contentGroup = root.GetComponent<CanvasGroup>();
            noticePlate = Box(canvasRoot, BottomCenter, 0, 46, 500, 44, Surface, true);
            noticePlate.raycastTarget = false;
            notice = Label(noticePlate.rectTransform, TopCenter, 0, 0, 0, 0, "", Body, Ink, TextAlignmentOptions.Center);
            Stretch(notice.rectTransform);
            notice.margin = new Vector4(18, 6, 18, 6);
            noticePlate.gameObject.SetActive(false);
            flash = Box(canvasRoot, TopLeft, 0, 0, 0, 0, new Color(Danger.r, Danger.g, Danger.b, 0), false);
            Stretch(flash.rectTransform);
            flash.raycastTarget = false;
        }

        private RectTransform Panel(RectTransform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            Color tint = Color.Lerp(Night, Surface, .46f);
            tint.a = .96f;
            var panel = Box(parent, anchor, x, y, width, height, tint, true).rectTransform;
            Trim(panel, new Color(Gold.r, Gold.g, Gold.b, .24f));
            return panel;
        }

        private Image Trim(RectTransform rect, Color color)
        {
            var edge = Box(rect, Center, 0, 0, 0, 0, color, true);
            edge.sprite = MoonArt.Outline;
            edge.raycastTarget = false;
            Stretch(edge.rectTransform);
            return edge;
        }

        private void Divider(RectTransform parent, float x, float y, float width)
        {
            Box(parent, TopLeft, x, y, width, 1, Color.Lerp(Surface, Gold, .27f), false).raycastTarget = false;
        }

        public void SetNotice(string value, float seconds = 0)
        {
            bool visible = !string.IsNullOrEmpty(value);
            noticePlate.gameObject.SetActive(visible);
            noticeUntil = seconds > 0 ? Time.unscaledTime + seconds : 0;
            if (!visible) return;
            notice.text = value;
            float width = Mathf.Clamp(notice.GetPreferredValues(value).x + 48, 160, 900);
            float height = notice.GetPreferredValues(value, width - 36, Mathf.Infinity).y + 20;
            noticePlate.rectTransform.sizeDelta = new Vector2(width, Mathf.Max(44, height));
            noticePlate.transform.SetAsLastSibling();
        }
        public void SetFlash(float alpha) { flash.color = new Color(Danger.r, Danger.g, Danger.b, alpha); flash.transform.SetAsLastSibling(); }

        private Button AddButton(RectTransform parent, Vector2 anchor, float x, float y, float width, float height,
            string label, Action action, bool primary, bool rowFocus = false)
        {
            Button button = UiPrefabs.InstantiateButton(parent);
            TextMeshProUGUI text;
            if (button == null)
            {
                Image image = Box(parent, anchor, x, y, width, height, Color.white, true);
                button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                text = Label(image.rectTransform, TopLeft, 0, 0, 0, 0, label, Body, primary ? Night : Ink, TextAlignmentOptions.Center);
                Stretch(text.rectTransform);
            }
            else
            {
                Place(button.GetComponent<RectTransform>(), parent, anchor, x, y, width, height);
                button.GetComponent<Image>().color = Color.white;
                text = button.GetComponentInChildren<TextMeshProUGUI>();
                text.text = label;
                text.color = primary ? Night : Ink;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                UseSize(text, Body);
            }
            if (!rowFocus && button.targetGraphic is Image faceImage)
            {
                faceImage.sprite = MoonArt.Surface;
                faceImage.type = Image.Type.Sliced;
                faceImage.pixelsPerUnitMultiplier = 2.4f;
                Trim((RectTransform)button.transform, primary ? new Color(1,1,.87f,.67f) : new Color(.64f,.85f,.87f,.22f));
            }
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.transition = Selectable.Transition.ColorTint;
            Color face = primary ? Accent : Surface;
            Tint(button, face);
            button.targetGraphic.CrossFadeColor(face, 0f, true, true);
            if (action != null) button.onClick.AddListener(() => action());
            Image focus = rowFocus
                ? Box((RectTransform)button.transform, new Vector2(0, .5f), 0, 0, 4, 38, Accent, false)
                : Box((RectTransform)button.transform, new Vector2(0, .5f), 10, 0, 3, 22, primary ? Night : Accent, false);
            focus.raycastTarget = false;
            button.gameObject.AddComponent<ButtonSpring>().SetFocusMark(focus);
            SnapText(button.GetComponent<RectTransform>());
            return button;
        }

        private static void Tint(Button button, Color color)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = Color.Lerp(color, Ink, .12f);
            colors.disabledColor = Color.Lerp(Surface, Night, .46f);
            colors.highlightedColor = Color.Lerp(color, Accent, .22f);
            colors.pressedColor = Color.Lerp(color, Color.black, .22f);
            colors.fadeDuration = .06f;
            button.colors = colors;
        }

        private Image Box(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Color color, bool rounded)
        {
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            Place(box.GetComponent<RectTransform>(), parent, anchor, x, y, width, height);
            Image image = box.GetComponent<Image>();
            image.color = color;
            if (rounded) { image.sprite = MoonArt.Surface; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2.4f; }
            return image;
        }

        private TextMeshProUGUI Label(RectTransform parent, Vector2 anchor, float x, float y, float width, float height,
            string value, float size, Color color, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = UiPrefabs.InstantiateLabel(parent);
            if (text == null)
            {
                var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                text = label.GetComponent<TextMeshProUGUI>();
            }
            Place(text.rectTransform, parent, anchor, x, y, width, height);
            text.text = value;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            UseSize(text, size);
            SnapText(text.rectTransform);
            return text;
        }

        // 轴心和锚点取同一个角：x 向右为正，y 是离上边（或下边）的距离。
        private static RectTransform Place(RectTransform rect, RectTransform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, anchor.y > .5f ? -y : y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = Vector2.one * .5f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // 横向占满、竖向居中的一条细槽。
        private static void Bar(RectTransform rect, float left, float right)
        {
            rect.anchorMin = new Vector2(left, .5f); rect.anchorMax = new Vector2(right, .5f); rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(0, 10);
        }

        private void ApplyTheme()
        {
            UIThemeManager theme = UIThemeManager.Instance;
            if (theme == null || !theme.Ready) return;
            if (theme.TryGetColor("text_primary", out Color ink)) Ink = ink;
            if (theme.TryGetColor("text_secondary", out Color dim)) Dim = dim;
            if (theme.TryGetColor("primary", out Color accent)) Accent = accent;
            if (theme.TryGetColor("accent", out Color amber)) Amber = amber;
            if (theme.TryGetColor("danger", out Color danger)) Danger = danger;
            if (theme.TryGetColor("surface", out Color surface)) Surface = surface;
            if (theme.TryGetColor("background", out Color night)) Night = night;
            Hollow = Color.Lerp(Night, Surface, .55f);
            Floor = Color.Lerp(Surface, Accent, .15f);
            FloorDeep = Color.Lerp(Surface, Accent, .055f);
            Display = Read(theme.GetFontSize("display"), 52);
            Headline = Read(theme.GetFontSize("headline"), 42);
            Title = Read(theme.GetFontSize("title"), 34);
            Body = Read(theme.GetFontSize("body"), 24);
            Caption = Read(theme.GetFontSize("caption"), 22);
            SpXxs = Read(theme.GetSpacing("xxs"), 4);
            SpXs = Read(theme.GetSpacing("xs"), 8);
            SpSm = Read(theme.GetSpacing("sm"), 12);
            SpMd = Read(theme.GetSpacing("md"), 16);
            SpLg = Read(theme.GetSpacing("lg"), 24);
            SpXl = Read(theme.GetSpacing("xl"), 32);
            SpXxl = Read(theme.GetSpacing("xxl"), 48);
            Margin = SpXl;
            ChipGap = SpXs;
        }

        private static int Read(int value, int fallback) => value > 0 ? value : fallback;

        private void Update()
        {
            RefreshTextScale();
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil) SetNotice("");
            AnimateScore();
            ReadBoardWheel();
            (inspectedArt ?? showcaseArt)?.Tick();
            if (menuStage == null || !menuStage.gameObject.activeInHierarchy || ModalOpen) return;
            AnimateSample();
            for (int i = 0; i < menuPulses.Count; i++)
            {
                Image pulse = menuPulses[i];
                if (pulse == null) continue;
                float wave = .55f + .45f * Mathf.Sin(Time.unscaledTime * 2.4f + menuPhases[i]);
                Color color = pulse.color;
                color.a = Mathf.Lerp(.56f, .94f, wave);
                pulse.color = color;
            }
        }

        // 把文字的左上角吸到屏幕像素上，避免小字骑在两个像素中间发虚。
        private void SnapText(RectTransform rect)
        {
            if (rect == null || canvasRoot == null) return;
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            if (canvas == null) return;
            float scale = canvas.scaleFactor;
            if (scale < 0.5f) return;
            Vector2 position = rect.anchoredPosition;
            rect.anchoredPosition = new Vector2(
                Mathf.Round(position.x * scale) / scale,
                Mathf.Round(position.y * scale) / scale);
        }

        // 位图字号按屏幕像素取整，布局仍用界面字号。窗口缩放变了就重栅格化。
        private void UseSize(TextMeshProUGUI text, float logicalSize)
        {
            if (text == null) return;
            RefreshTextScale();
            ApplyBitmap(text, logicalSize);
        }

        private void ApplyBitmap(TextMeshProUGUI text, float logicalSize)
        {
            float scale = textScale < 0.5f ? 1f : textScale;
            int raster = Mathf.Max(8, Mathf.RoundToInt(logicalSize * scale));
            TMP_FontAsset asset = BitmapFont(raster);
            text.font = asset;
            text.fontSharedMaterial = asset.material;
            text.fontSize = logicalSize;
            text.extraPadding = true;
            text.enableAutoSizing = false;
            text.outlineWidth = 0f;
        }

        private void RefreshTextScale()
        {
            if (canvasRoot == null) return;
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            if (canvas == null) return;
            float scale = canvas.scaleFactor;
            if (scale < 0.5f) return;
            if (Mathf.Abs(scale - textScale) < 0.02f) return;
            textScale = scale;
            if (bitmapFonts.Count == 0) return;
            TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            var sizes = new float[texts.Length];
            for (int i = 0; i < texts.Length; i++) sizes[i] = texts[i].fontSize;
            ClearBitmapFonts();
            for (int i = 0; i < texts.Length; i++)
                if (texts[i] != null) ApplyBitmap(texts[i], sizes[i]);
        }

        private TMP_FontAsset BitmapFont(int pointSize)
        {
            if (bitmapFonts.TryGetValue(pointSize, out TMP_FontAsset cached) && cached != null) return cached;
            int atlas = pointSize >= 48 ? 2048 : 1024;
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(sourceFont, pointSize, 4,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SMOOTH_HINTED, atlas, atlas, AtlasPopulationMode.Dynamic, true);
            Shader bitmap = Resources.Load<Shader>("Shaders/UIText");
            if (bitmap == null) bitmap = Shader.Find("SanBuQi/UIText");
            Material face = asset.material;
            if (face != null && bitmap != null)
            {
                face.shader = bitmap;
                if (asset.atlasTexture != null) face.SetTexture("_MainTex", asset.atlasTexture);
            }
            if (asset.atlasTextures != null)
                foreach (Texture2D texture in asset.atlasTextures)
                    if (texture != null)
                    {
                        texture.filterMode = FilterMode.Bilinear;
                        texture.anisoLevel = 0;
                        texture.wrapMode = TextureWrapMode.Clamp;
                    }
            bitmapFonts[pointSize] = asset;
            return asset;
        }

        private void ClearBitmapFonts()
        {
            foreach (TMP_FontAsset asset in bitmapFonts.Values) ReleaseFontAsset(asset);
            bitmapFonts.Clear();
        }

        private static void ReleaseFontAsset(TMP_FontAsset asset)
        {
            if (asset == null) return;
            if (asset.atlasTextures != null)
                foreach (Texture2D atlas in asset.atlasTextures)
                    if (atlas != null) Destroy(atlas);
            if (asset.material != null) Destroy(asset.material);
            Destroy(asset);
        }

        private void OnDestroy()
        {
            ReleaseLens();
            ReleaseReplayPlates();
            ClearBitmapFonts();
        }
    }
}
