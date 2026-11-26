using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SanBuQi.Presentation
{
    /// <summary>
    /// 从 StreamingAssets/Config 读取界面配色。菜单和 HUD 在搭界面之前取用。
    /// </summary>
    public class UIThemeManager : MonoBehaviour
    {
        public static UIThemeManager Instance { get; private set; }

        [System.Serializable]
        public class ColorPalette
        {
            public string primary;
            public string secondary;
            public string accent;
            public string danger;
            public string success;
            public string warning;
            public string info;
            public string surface;
            public string background;
            public string text_primary;
            public string text_secondary;
            public string text_hint;
            public string border;
        }

        [System.Serializable]
        public class Typography
        {
            public string font_primary;
            public string font_bold;
            public Dictionary<string, int> sizes;
        }

        [System.Serializable]
        public class Spacing
        {
            public int xxs;
            public int xs;
            public int sm;
            public int md;
            public int lg;
            public int xl;
            public int xxl;
        }

        [System.Serializable]
        private class ThemeFile
        {
            public string version;
            public string name;
            public string theme;
            public string description;
            public ColorPalette colors;
            public Typography typography;
            public Spacing spacing;
        }

        private ThemeFile current;
        private readonly Dictionary<string, Color> colorCache = new Dictionary<string, Color>();

        public bool Ready => current != null && current.colors != null;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void LoadTheme(string themeName)
        {
            if (string.IsNullOrEmpty(themeName) || themeName == "default") themeName = "modern-flat";
            string path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config", "ui-theme-" + themeName + ".json");
            if (!File.Exists(path))
            {
                Debug.LogWarning("界面主题文件不存在：" + path);
                return;
            }

            ThemeFile theme = JsonConvert.DeserializeObject<ThemeFile>(File.ReadAllText(path));
            if (theme == null || theme.colors == null)
            {
                Debug.LogWarning("界面主题无法读取：" + path);
                return;
            }

            current = theme;
            CacheColors();
        }

        private void CacheColors()
        {
            colorCache.Clear();
            var colorProps = current.colors.GetType().GetFields();
            foreach (var prop in colorProps)
            {
                if (prop.GetValue(current.colors) is string value &&
                    ColorUtility.TryParseHtmlString(value, out Color color))
                    colorCache[prop.Name] = color;
            }
        }

        public bool TryGetColor(string colorName, out Color color)
        {
            if (colorCache.TryGetValue(colorName, out color)) return true;
            color = Color.white;
            return false;
        }

        public Color GetColor(string colorName)
        {
            return TryGetColor(colorName, out Color color) ? color : Color.white;
        }

        public int GetFontSize(string sizeKey)
        {
            if (current != null && current.typography != null && current.typography.sizes != null &&
                current.typography.sizes.TryGetValue(sizeKey, out int size))
                return size;
            return 16;
        }

        public int GetSpacing(string spacingKey)
        {
            if (current == null || current.spacing == null) return 0;
            var spacing = current.spacing.GetType().GetField(spacingKey);
            return spacing != null ? (int)spacing.GetValue(current.spacing) : 0;
        }

        public void SetUseSprites(bool useSprites)
        {
            Shapes.SetUseSprites(useSprites);
        }
    }
}
