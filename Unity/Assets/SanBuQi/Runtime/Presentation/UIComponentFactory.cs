using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SanBuQi.Presentation
{
/// <summary>
/// 运行时创建按钮、面板和滑块。正式菜单仍由 GameHud 排版，这里供需要临时界面的地方调用。
/// </summary>
public class UIComponentFactory : MonoBehaviour
{
    [System.Serializable]
    public class ButtonConfig
    {
        public string label;
        public Color backgroundColor;
        public Color textColor;
        public float width = 200;
        public float height = 44;
    }

    [System.Serializable]
    public class PanelConfig
    {
        public string title;
        public Vector2 size = new Vector2(680, 400);
        public Color backgroundColor;
        public bool hasBorder = true;
    }

    public static UIComponentFactory Instance { get; private set; }

    private RectTransform containerRoot;
    private Canvas canvas;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        canvas = FindObjectOfType<Canvas>();
        containerRoot = GetComponent<RectTransform>();
    }

    /// <summary>
    /// 创建按钮
    /// </summary>
    public Button CreateButton(ButtonConfig config, RectTransform parent = null)
    {
        Button prefabButton = UiPrefabs.InstantiateButton(parent != null ? parent : containerRoot);
        if (prefabButton != null)
        {
            var metricsFromPrefab = UIConfigManager.Instance != null
                ? UIConfigManager.Instance.GetButtonConfig()
                : new UIConfigManager.ButtonComponentConfig();
            var prefabRect = prefabButton.GetComponent<RectTransform>();
            prefabRect.sizeDelta = new Vector2(config.width, config.height > 0 ? config.height : metricsFromPrefab.height);
            prefabButton.GetComponent<Image>().color = config.backgroundColor;
            var prefabText = prefabButton.GetComponentInChildren<TextMeshProUGUI>();
            prefabText.text = config.label;
            prefabText.color = config.textColor;
            prefabText.fontSize = metricsFromPrefab.font_size > 0 ? metricsFromPrefab.font_size : 14;
            prefabText.alignment = TextAlignmentOptions.Center;
            return prefabButton;
        }

        var buttonGO = new GameObject("Button");
        var rectTransform = buttonGO.AddComponent<RectTransform>();
        var image = buttonGO.AddComponent<Image>();
        var button = buttonGO.AddComponent<Button>();

        // 设置布局
        if (parent != null)
            rectTransform.SetParent(parent, false);
        else
            rectTransform.SetParent(containerRoot, false);

        var metrics = UIConfigManager.Instance != null
            ? UIConfigManager.Instance.GetButtonConfig()
            : new UIConfigManager.ButtonComponentConfig();
        rectTransform.sizeDelta = new Vector2(config.width, config.height > 0 ? config.height : metrics.height);

        Sprite face = UiSprites.Get("buttons", "normal");
        image.sprite = face != null ? face : Shapes.Panel;
        image.type = Image.Type.Sliced;
        image.color = config.backgroundColor;

        // 添加文本
        var textGO = new GameObject("Text");
        var textTransform = textGO.AddComponent<RectTransform>();
        var textComponent = textGO.AddComponent<TextMeshProUGUI>();

        textTransform.SetParent(rectTransform, false);
        textTransform.anchorMin = Vector2.zero;
        textTransform.anchorMax = Vector2.one;
        textTransform.offsetMin = Vector2.zero;
        textTransform.offsetMax = Vector2.zero;

        textComponent.text = config.label;
        textComponent.color = config.textColor;
        textComponent.alignment = TextAlignmentOptions.Center;
        textComponent.fontSize = metrics.font_size > 0 ? metrics.font_size : 14;

        button.targetGraphic = image;
        if (face != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.highlightedSprite = UiSprites.Get("buttons", "hover");
            state.pressedSprite = UiSprites.Get("buttons", "pressed");
            state.disabledSprite = UiSprites.Get("buttons", "disabled");
            button.spriteState = state;
        }

        return button;
    }

    /// <summary>
    /// 创建面板
    /// </summary>
    public Image CreatePanel(PanelConfig config, RectTransform parent = null)
    {
        Image prefabPanel = UiPrefabs.InstantiatePanel(parent != null ? parent : containerRoot);
        if (prefabPanel != null)
        {
            prefabPanel.rectTransform.sizeDelta = config.size;
            prefabPanel.color = config.backgroundColor;
            if (!string.IsNullOrEmpty(config.title))
            {
                var title = CreateLabel(config.title, 36, prefabPanel.rectTransform);
                title.alignment = TextAlignmentOptions.TopLeft;
            }
            return prefabPanel;
        }

        var panelGO = new GameObject("Panel");
        var rectTransform = panelGO.AddComponent<RectTransform>();
        var image = panelGO.AddComponent<Image>();
        var layoutGroup = panelGO.AddComponent<VerticalLayoutGroup>();

        if (parent != null)
            rectTransform.SetParent(parent, false);
        else
            rectTransform.SetParent(containerRoot, false);

        rectTransform.sizeDelta = config.size;

        image.color = config.backgroundColor;
        Sprite plate = UiSprites.Get("panels", "large");
        image.sprite = plate != null ? plate : Shapes.Panel;
        image.type = Image.Type.Sliced;

        layoutGroup.padding = new RectOffset(20, 20, 20, 20);
        layoutGroup.spacing = 10;

        // 添加标题
        if (!string.IsNullOrEmpty(config.title))
        {
            var titleGO = new GameObject("Title");
            var titleTransform = titleGO.AddComponent<RectTransform>();
            var titleText = titleGO.AddComponent<TextMeshProUGUI>();

            titleTransform.SetParent(rectTransform, false);
            titleTransform.sizeDelta = new Vector2(config.size.x - 40, 50);

            titleText.text = config.title;
            titleText.fontSize = 36;
            titleText.alignment = TextAlignmentOptions.TopLeft;
        }

        return image;
    }

    /// <summary>
    /// 创建滑块
    /// </summary>
    public Slider CreateSlider(RectTransform parent = null, float width = 300, float height = 40)
    {
        Slider prefabSlider = UiPrefabs.InstantiateSlider(parent != null ? parent : containerRoot);
        if (prefabSlider != null)
        {
            prefabSlider.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            return prefabSlider;
        }

        var sliderGO = new GameObject("Slider");
        var rectTransform = sliderGO.AddComponent<RectTransform>();
        var slider = sliderGO.AddComponent<Slider>();

        if (parent != null)
            rectTransform.SetParent(parent, false);
        else
            rectTransform.SetParent(containerRoot, false);

        rectTransform.sizeDelta = new Vector2(width, height);

        // 背景（轨道）
        var backgroundGO = new GameObject("Background");
        var bgTransform = backgroundGO.AddComponent<RectTransform>();
        var bgImage = backgroundGO.AddComponent<Image>();

        bgTransform.SetParent(rectTransform, false);
        bgTransform.anchorMin = new Vector2(0, 0.5f);
        bgTransform.anchorMax = new Vector2(1, 0.5f);
        bgTransform.sizeDelta = new Vector2(0, 4);

        bgImage.color = ColorOf("secondary", new Color(.18f, .48f, .57f));
        Sprite track = UiSprites.Get("elements", "slider_track");
        bgImage.sprite = track != null ? track : Shapes.Tile;
        bgImage.type = Image.Type.Sliced;

        // 滑块
        var fillGO = new GameObject("Handle");
        var fillTransform = fillGO.AddComponent<RectTransform>();
        var fillImage = fillGO.AddComponent<Image>();

        fillTransform.SetParent(rectTransform, false);
        fillTransform.sizeDelta = new Vector2(24, 24);

        fillImage.color = ColorOf("primary", new Color(.38f, .91f, .82f));
        Sprite thumb = UiSprites.Get("elements", "slider_thumb");
        fillImage.sprite = thumb != null ? thumb : Shapes.Disc;

        slider.targetGraphic = fillImage;
        slider.handleRect = fillTransform;

        return slider;
    }

    /// <summary>
    /// 创建文本标签
    /// </summary>
    public TextMeshProUGUI CreateLabel(string text, int fontSize = 16, RectTransform parent = null)
    {
        var labelGO = new GameObject("Label");
        var rectTransform = labelGO.AddComponent<RectTransform>();
        var textComponent = labelGO.AddComponent<TextMeshProUGUI>();

        if (parent != null)
            rectTransform.SetParent(parent, false);
        else
            rectTransform.SetParent(containerRoot, false);

        rectTransform.sizeDelta = new Vector2(200, 50);

        textComponent.text = text;
        textComponent.fontSize = fontSize;
        textComponent.color = ColorOf("text_primary", new Color(.91f, .92f, .92f));

        return textComponent;
    }

    private static Color ColorOf(string name, Color fallback)
    {
        UIThemeManager theme = UIThemeManager.Instance;
        if (theme != null && theme.TryGetColor(name, out Color color)) return color;
        return fallback;
    }
}
}
